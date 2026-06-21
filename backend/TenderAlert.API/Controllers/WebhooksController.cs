using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TenderAlert.Application.Interfaces;
using TenderAlert.Application.Services;

namespace TenderAlert.API.Controllers;

[AllowAnonymous]
[DisableRateLimiting]
[ApiController]
[Route("api/webhooks")]
public class WebhooksController : ControllerBase
{
    private readonly WhatsAppInboundService _inbound;
    private readonly IPaystackService _paystack;
    private readonly BillingService _billing;
    private readonly ILogger<WebhooksController> _logger;
    private readonly string _token;

    public WebhooksController(
        WhatsAppInboundService inbound, IPaystackService paystack, BillingService billing,
        IConfiguration config, ILogger<WebhooksController> logger)
    {
        _inbound = inbound;
        _paystack = paystack;
        _billing = billing;
        _logger = logger;
        _token = config["Evolution:WebhookToken"] ?? "";
    }

    /// <summary>
    /// Evolution API inbound message webhook. The secret <paramref name="token"/> in the path
    /// authenticates the caller (configure the same value in the Evolution webhook URL).
    /// </summary>
    [HttpPost("whatsapp/{token}")]
    public async Task<IActionResult> WhatsApp(string token, [FromBody] EvolutionWebhook payload, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_token) || !FixedTimeEquals(token, _token))
            return Unauthorized();

        try
        {
            if (string.Equals(payload?.Event, "messages.upsert", StringComparison.OrdinalIgnoreCase))
            {
                var data = payload!.Data;
                if (data?.Key is not null && !data.Key.FromMe)
                {
                    var text = data.Message?.Conversation ?? data.Message?.ExtendedTextMessage?.Text;
                    await _inbound.ProcessAsync(data.Key.RemoteJid ?? "", text, ct);
                }
            }
        }
        catch (Exception ex)
        {
            // Never fail a webhook — Evolution would retry-storm. Log and ack.
            _logger.LogError(ex, "WhatsApp webhook processing failed");
        }

        return Ok();
    }

    /// <summary>
    /// Paystack webhook. Verifies the HMAC signature over the raw body, then re-verifies the
    /// transaction server-side before applying — never trust the payload alone.
    /// </summary>
    [HttpPost("paystack")]
    public async Task<IActionResult> Paystack(CancellationToken ct)
    {
        Request.EnableBuffering();
        string raw;
        using (var reader = new StreamReader(Request.Body, Encoding.UTF8, leaveOpen: true))
            raw = await reader.ReadToEndAsync(ct);

        var signature = Request.Headers["x-paystack-signature"].FirstOrDefault();
        if (!_paystack.VerifySignature(raw, signature))
            return Unauthorized();

        try
        {
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            var ev = root.TryGetProperty("event", out var e) ? e.GetString() : null;

            if (string.Equals(ev, "charge.success", StringComparison.OrdinalIgnoreCase)
                && root.TryGetProperty("data", out var data)
                && data.TryGetProperty("reference", out var refEl)
                && refEl.GetString() is { Length: > 0 } reference)
            {
                await _billing.VerifyAndApplyAsync(reference, ct);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Paystack webhook processing failed");
        }

        return Ok();
    }

    private static bool FixedTimeEquals(string a, string b)
        => CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));

    // ---------- Evolution payload (loose — only the fields we use) ----------

    public class EvolutionWebhook
    {
        public string? Event { get; set; }
        public string? Instance { get; set; }
        public EvolutionData? Data { get; set; }
    }

    public class EvolutionData
    {
        public EvolutionKey? Key { get; set; }
        public EvolutionMessage? Message { get; set; }
        public string? PushName { get; set; }
    }

    public class EvolutionKey
    {
        public string? RemoteJid { get; set; }
        public bool FromMe { get; set; }
        public string? Id { get; set; }
    }

    public class EvolutionMessage
    {
        public string? Conversation { get; set; }
        public ExtendedText? ExtendedTextMessage { get; set; }
    }

    public class ExtendedText
    {
        public string? Text { get; set; }
    }
}
