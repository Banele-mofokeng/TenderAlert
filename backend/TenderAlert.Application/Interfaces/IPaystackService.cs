namespace TenderAlert.Application.Interfaces;

public record PaystackInit(bool Success, string? AuthorizationUrl, string? Reference, string? Error);

public record PaystackVerify(
    bool Success,
    string? Status,
    long AmountCents,
    string? Reference,
    string? CustomerEmail,
    IReadOnlyDictionary<string, string>? Metadata);

/// <summary>Thin Paystack REST client (ZAR). Amounts are in cents (lowest denomination).</summary>
public interface IPaystackService
{
    Task<PaystackInit> InitializeAsync(
        string email, long amountCents, IReadOnlyDictionary<string, string> metadata,
        string? callbackUrl, CancellationToken ct = default);

    Task<PaystackVerify> VerifyAsync(string reference, CancellationToken ct = default);

    /// <summary>Validate the x-paystack-signature header (HMAC-SHA512 of the raw body).</summary>
    bool VerifySignature(string rawBody, string? signature);
}
