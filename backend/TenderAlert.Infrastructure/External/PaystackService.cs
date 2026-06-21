using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TenderAlert.Application.Interfaces;

namespace TenderAlert.Infrastructure.External;

/// <summary>Paystack REST client. Base URL + bearer auth configured in DI.</summary>
public class PaystackService : IPaystackService
{
    private readonly HttpClient _http;
    private readonly ILogger<PaystackService> _logger;
    private readonly string _secretKey;

    public PaystackService(HttpClient http, IConfiguration config, ILogger<PaystackService> logger)
    {
        _http = http;
        _logger = logger;
        _secretKey = config["Paystack:SecretKey"] ?? "";
    }

    public async Task<PaystackInit> InitializeAsync(
        string email, long amountCents, IReadOnlyDictionary<string, string> metadata,
        string? callbackUrl, CancellationToken ct = default)
    {
        try
        {
            var payload = new
            {
                email,
                amount = amountCents,
                currency = "ZAR",
                callback_url = callbackUrl,
                metadata
            };

            var resp = await _http.PostAsJsonAsync("transaction/initialize", payload, ct);
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            var root = doc.RootElement;

            if (!resp.IsSuccessStatusCode || !GetBool(root, "status"))
            {
                var msg = GetString(root, "message") ?? resp.StatusCode.ToString();
                _logger.LogWarning("Paystack initialize failed: {Message}", msg);
                return new PaystackInit(false, null, null, msg);
            }

            var data = root.GetProperty("data");
            return new PaystackInit(true, GetString(data, "authorization_url"), GetString(data, "reference"), null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Paystack initialize threw");
            return new PaystackInit(false, null, null, "Payment provider error");
        }
    }

    public async Task<PaystackVerify> VerifyAsync(string reference, CancellationToken ct = default)
    {
        try
        {
            var resp = await _http.GetAsync($"transaction/verify/{Uri.EscapeDataString(reference)}", ct);
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            var root = doc.RootElement;

            if (!resp.IsSuccessStatusCode || !GetBool(root, "status"))
                return new PaystackVerify(false, null, 0, reference, null, null);

            var data = root.GetProperty("data");
            var status = GetString(data, "status");
            var amount = data.TryGetProperty("amount", out var a) && a.TryGetInt64(out var amt) ? amt : 0;
            var email = data.TryGetProperty("customer", out var c) ? GetString(c, "email") : null;
            var metadata = ReadMetadata(data);

            return new PaystackVerify(
                Success: string.Equals(status, "success", StringComparison.OrdinalIgnoreCase),
                Status: status, AmountCents: amount, Reference: GetString(data, "reference") ?? reference,
                CustomerEmail: email, Metadata: metadata);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Paystack verify threw for {Reference}", reference);
            return new PaystackVerify(false, null, 0, reference, null, null);
        }
    }

    public bool VerifySignature(string rawBody, string? signature)
    {
        if (string.IsNullOrEmpty(signature) || string.IsNullOrEmpty(_secretKey)) return false;

        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(_secretKey));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(rawBody));
        var computed = Convert.ToHexString(hash).ToLowerInvariant();

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computed), Encoding.UTF8.GetBytes(signature.ToLowerInvariant()));
    }

    private static IReadOnlyDictionary<string, string>? ReadMetadata(JsonElement data)
    {
        if (!data.TryGetProperty("metadata", out var meta)) return null;

        // Paystack may return metadata as an object or a JSON string.
        if (meta.ValueKind == JsonValueKind.String)
        {
            try { meta = JsonDocument.Parse(meta.GetString() ?? "{}").RootElement; }
            catch { return null; }
        }
        if (meta.ValueKind != JsonValueKind.Object) return null;

        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var prop in meta.EnumerateObject())
            dict[prop.Name] = prop.Value.ValueKind == JsonValueKind.String
                ? prop.Value.GetString() ?? ""
                : prop.Value.ToString();
        return dict;
    }

    private static string? GetString(JsonElement el, string name)
        => el.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static bool GetBool(JsonElement el, string name)
        => el.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;
}
