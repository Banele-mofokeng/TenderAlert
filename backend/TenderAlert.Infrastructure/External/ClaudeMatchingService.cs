using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TenderAlert.Application.Interfaces;
using TenderAlert.Domain.Entities;

namespace TenderAlert.Infrastructure.External;

/// <summary>
/// Scores tender-vs-profile relevance using the Anthropic API (Claude Haiku for cost efficiency).
/// Guardrails: per-day call budget + retry with exponential backoff on rate limits / transient errors.
/// </summary>
public class ClaudeMatchingService : IMatchingService
{
    private readonly HttpClient _http;
    private readonly ILlmBudget _budget;
    private readonly ILogger<ClaudeMatchingService> _logger;
    private readonly string _model;
    private readonly int _maxRetries;

    public ClaudeMatchingService(HttpClient http, IConfiguration config, ILlmBudget budget, ILogger<ClaudeMatchingService> logger)
    {
        _http = http;
        _budget = budget;
        _logger = logger;
        _model = config["Anthropic:Model"] ?? "claude-haiku-4-5-20251001";
        _maxRetries = config.GetValue("Anthropic:MaxRetries", 3);
    }

    public async Task<MatchResult> ScoreAsync(Tender tender, SmmeProfile profile, CancellationToken ct = default)
    {
        // Daily budget gate — refuse before spending anything.
        if (!_budget.TryConsume())
        {
            _logger.LogWarning("LLM daily budget exhausted — skipping scoring for tender {Ocid}", tender.Ocid);
            return new MatchResult(0, "Daily AI budget reached - skipped");
        }

        var prompt = $"""
You are a South African government tender matching engine. Score how well this tender matches this company.

TENDER:
Title: {tender.Title}
Description: {Truncate(tender.Description, 1500)}
Category: {tender.Category} / {tender.MainProcurementCategory}
Province: {tender.Province}
Eligibility: {Truncate(tender.EligibilityCriteria, 500)}
Estimated value: {tender.EstimatedValue?.ToString("N0") ?? "unknown"} {tender.Currency}

COMPANY:
Name: {profile.CompanyName}
Capabilities: {profile.CapabilityStatement}
Service provinces: {profile.Provinces}
CIDB grading: {profile.CidbGrading ?? "none"}
B-BBEE level: {profile.BbbeeLevel ?? "unknown"}
Contract value range: {profile.MinContractValue?.ToString("N0") ?? "any"} - {profile.MaxContractValue?.ToString("N0") ?? "any"}

""" + "\nRespond with ONLY a JSON object, no markdown fences, in this exact shape:\n{\"score\": <integer 0-100>, \"reason\": \"<one sentence, max 20 words, why it matches or not>\"}";

        var request = new
        {
            model = _model,
            max_tokens = 200,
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
                    var text = body?.Content?.FirstOrDefault(c => c.Type == "text")?.Text ?? "{}";
                    text = text.Replace("```json", "").Replace("```", "").Trim();

                    var parsed = JsonSerializer.Deserialize<ScorePayload>(text);
                    return new MatchResult(
                        Math.Clamp(parsed?.Score ?? 0, 0, 100),
                        parsed?.Reason ?? "No reason provided");
                }

                // Non-retryable client errors (bad request, auth, payload too large) — stop now.
                if (!IsRetryable(response.StatusCode) || attempt >= _maxRetries)
                {
                    var errBody = await response.Content.ReadAsStringAsync(ct);
                    _logger.LogError("Anthropic call failed ({Status}) after {Attempts} attempt(s): {Body}",
                        response.StatusCode, attempt + 1, Truncate(errBody, 300));
                    return new MatchResult(0, "Scoring failed - will retry next cycle");
                }

                var delay = BackoffDelay(attempt, response.Headers.RetryAfter?.Delta);
                _logger.LogWarning("Anthropic {Status} — retry {Next}/{Max} in {Delay}ms",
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
                _logger.LogWarning(ex, "Anthropic call threw — retry {Next}/{Max} in {Delay}ms",
                    attempt + 1, _maxRetries, delay.TotalMilliseconds);
                await Task.Delay(delay, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Anthropic call failed permanently for tender {Ocid}", tender.Ocid);
                return new MatchResult(0, "Scoring failed - will retry next cycle");
            }
        }
    }

    private static bool IsRetryable(HttpStatusCode status) =>
        status == HttpStatusCode.TooManyRequests          // 429
        || status == HttpStatusCode.RequestTimeout        // 408
        || status == HttpStatusCode.InternalServerError   // 500
        || status == HttpStatusCode.BadGateway            // 502
        || status == HttpStatusCode.ServiceUnavailable    // 503
        || status == HttpStatusCode.GatewayTimeout        // 504
        || (int)status == 529;                            // Anthropic "overloaded"

    /// <summary>Honor server Retry-After, else exponential backoff (1s,2s,4s…) with jitter.</summary>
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

    private class ScorePayload
    {
        [JsonPropertyName("score")] public int Score { get; set; }
        [JsonPropertyName("reason")] public string? Reason { get; set; }
    }
}
