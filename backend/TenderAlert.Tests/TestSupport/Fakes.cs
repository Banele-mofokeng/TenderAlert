using TenderAlert.Application.Interfaces;
using TenderAlert.Domain.Entities;

namespace TenderAlert.Tests.TestSupport;

/// <summary>Records which profiles were scored (in order) and returns a fixed score.</summary>
public class FakeMatchingService : IMatchingService
{
    private readonly int _score;
    private readonly string _reason;
    public List<string> ScoredProfiles { get; } = new();

    public FakeMatchingService(int score = 90, string reason = "fake match")
    {
        _score = score;
        _reason = reason;
    }

    public Task<MatchResult> ScoreAsync(Tender tender, SmmeProfile profile, CancellationToken ct = default)
    {
        ScoredProfiles.Add(profile.CompanyName);
        return Task.FromResult(new MatchResult(_score, _reason));
    }
}

/// <summary>Records sent messages; reports delivery success per configuration.</summary>
public class FakeWhatsAppService : IWhatsAppService
{
    private readonly bool _delivered;
    public List<(string Number, string Message)> Sent { get; } = new();

    public FakeWhatsAppService(bool delivered = true) => _delivered = delivered;

    public Task<bool> SendTextAsync(string number, string message, CancellationToken ct = default)
    {
        Sent.Add((number, message));
        return Task.FromResult(_delivered);
    }
}

/// <summary>Configurable Paystack stub for billing tests.</summary>
public class FakePaystackService : IPaystackService
{
    public PaystackInit InitResult { get; set; } = new(true, "https://paystack.test/auth", "ref_test", null);
    public PaystackVerify VerifyResult { get; set; } = new(true, "success", 49900, "ref_test", "user@test.com", null);
    public bool SignatureValid { get; set; } = true;

    public Task<PaystackInit> InitializeAsync(
        string email, long amountCents, IReadOnlyDictionary<string, string> metadata,
        string? callbackUrl, CancellationToken ct = default)
        => Task.FromResult(InitResult);

    public Task<PaystackVerify> VerifyAsync(string reference, CancellationToken ct = default)
        => Task.FromResult(VerifyResult);

    public bool VerifySignature(string rawBody, string? signature) => SignatureValid;
}
