using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TenderAlert.Application.Interfaces;
using TenderAlert.Domain.Entities;

namespace TenderAlert.Infrastructure.External;

/// <summary>
/// Generates a first-draft bid response with the Anthropic API. User-triggered and low-volume,
/// so it defaults to a stronger model than matching. Shares the daily LLM budget + retry policy.
/// </summary>
public class ClaudeBidDraftService : IBidDraftService
{
    private readonly HttpClient _http;
    private readonly ILlmBudget _budget;
    private readonly ILogger<ClaudeBidDraftService> _logger;
    private readonly string _model;
    private readonly int _maxRetries;

    public ClaudeBidDraftService(HttpClient http, IConfiguration config, ILlmBudget budget, ILogger<ClaudeBidDraftService> logger)
    {
        _http = http;
        _budget = budget;
        _logger = logger;
        _model = config["Anthropic:DraftModel"] ?? "claude-sonnet-4-6";
        _maxRetries = config.GetValue("Anthropic:MaxRetries", 3);
    }

    public async Task<string?> DraftAsync(Tender tender, SmmeProfile profile, CancellationToken ct = default)
    {
        if (!_budget.TryConsume())
        {
            _logger.LogWarning("LLM daily budget exhausted — skipping bid draft for tender {Ocid}", tender.Ocid);
            return null;
        }

        var prompt = $"""
You are an expert South African government tender bid writer helping an SMME respond to a tender.
Write a professional first-draft bid response the company can refine and submit. Use the company's
real capabilities — do NOT invent certifications, references, or experience it did not provide.
Where information is missing, insert a clearly marked placeholder like [INSERT: tax clearance number].

TENDER
Title: {tender.Title}
Reference: {tender.Ocid}
Buyer: {tender.ProcuringEntityName ?? tender.BuyerName}
Description: {Truncate(tender.Description, 2500)}
Category: {tender.Category} / {tender.MainProcurementCategory}
Province / delivery: {tender.Province} / {tender.DeliveryLocation}
Eligibility criteria: {Truncate(tender.EligibilityCriteria, 1200)}
Special conditions: {Truncate(tender.SpecialConditions, 1200)}
Closing date: {tender.TenderPeriodEnd:dd MMM yyyy}

COMPANY
Name: {profile.CompanyName}
Registration no: {profile.RegistrationNumber ?? "[INSERT]"}
CSD no: {profile.CsdNumber ?? "[INSERT]"}
CIDB grading: {profile.CidbGrading ?? "none"}
B-BBEE level: {profile.BbbeeLevel ?? "[INSERT]"}
Capabilities: {profile.CapabilityStatement}

Produce the draft in markdown with these sections:
1. Cover letter (addressed to the buyer)
2. Company introduction & relevant experience
3. Understanding of requirements
4. Proposed approach / methodology
5. Compliance & supporting documents checklist (list what the company must attach)
6. Pricing note (guidance only — remind them to complete the official pricing schedule)

Keep it concise and professional. Output ONLY the markdown draft, no preamble.
""";

        var request = new
        {
            model = _model,
            max_tokens = 3000,
            messages = new[] { new { role = "user", content = prompt } }
        };

        for (var attempt = 0; ; attempt++)
        {
            try
            {
                var response = await _http.PostAsJsonAsync("v1/messages", request, ct);

                if (response.IsSuccessStatusCode)
                {
                    var body = await response.Content.ReadFromJsonAsync<AnthropicResponse>(cancellationToken: ct);
                    var text = body?.Content?.FirstOrDefault(c => c.Type == "text")?.Text;
                    return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
                }

                if (!IsRetryable(response.StatusCode) || attempt >= _maxRetries)
                {
                    var errBody = await response.Content.ReadAsStringAsync(ct);
                    _logger.LogError("Anthropic bid-draft failed ({Status}) after {Attempts} attempt(s): {Body}",
                        response.StatusCode, attempt + 1, Truncate(errBody, 300));
                    return null;
                }

                var delay = BackoffDelay(attempt, response.Headers.RetryAfter?.Delta);
                _logger.LogWarning("Anthropic bid-draft {Status} — retry {Next}/{Max} in {Delay}ms",
                    response.StatusCode, attempt + 1, _maxRetries, delay.TotalMilliseconds);
                await Task.Delay(delay, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (attempt < _maxRetries)
            {
                var delay = BackoffDelay(attempt, null);
                _logger.LogWarning(ex, "Anthropic bid-draft threw — retry {Next}/{Max} in {Delay}ms",
                    attempt + 1, _maxRetries, delay.TotalMilliseconds);
                await Task.Delay(delay, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Anthropic bid-draft failed permanently for tender {Ocid}", tender.Ocid);
                return null;
            }
        }
    }

    private static bool IsRetryable(HttpStatusCode status) =>
        status == HttpStatusCode.TooManyRequests
        || status == HttpStatusCode.RequestTimeout
        || status == HttpStatusCode.InternalServerError
        || status == HttpStatusCode.BadGateway
        || status == HttpStatusCode.ServiceUnavailable
        || status == HttpStatusCode.GatewayTimeout
        || (int)status == 529;

    private static TimeSpan BackoffDelay(int attempt, TimeSpan? retryAfter)
    {
        if (retryAfter is { } ra && ra > TimeSpan.Zero)
            return ra;
        var baseMs = 1000 * Math.Pow(2, attempt);
        var jitter = Random.Shared.Next(0, 250);
        return TimeSpan.FromMilliseconds(baseMs + jitter);
    }

    private static string Truncate(string? value, int max)
        => string.IsNullOrEmpty(value) ? "" : value.Length <= max ? value : value[..max];

    private class AnthropicResponse
    {
        [JsonPropertyName("content")] public List<ContentBlock>? Content { get; set; }
    }

    private class ContentBlock
    {
        [JsonPropertyName("type")] public string? Type { get; set; }
        [JsonPropertyName("text")] public string? Text { get; set; }
    }
}
