using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TenderAlert.Application.Billing;
using TenderAlert.Application.Interfaces;
using TenderAlert.Domain.Entities;

namespace TenderAlert.Application.Services;

/// <summary>Subscription billing via Paystack: checkout, verification, and idempotent upgrades.</summary>
public class BillingService
{
    private readonly IAppDbContext _db;
    private readonly IPaystackService _paystack;
    private readonly ILogger<BillingService> _logger;

    public BillingService(IAppDbContext db, IPaystackService paystack, ILogger<BillingService> logger)
    {
        _db = db;
        _paystack = paystack;
        _logger = logger;
    }

    /// <summary>Start a checkout for a paid tier. Returns the Paystack authorization URL.</summary>
    public async Task<PaystackInit> CheckoutAsync(Guid userId, SubscriptionTier tier, string? callbackUrl, CancellationToken ct = default)
    {
        if (!TierPlan.IsPurchasable(tier))
            return new PaystackInit(false, null, null, "That plan is not available for purchase.");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return new PaystackInit(false, null, null, "User not found.");

        var metadata = new Dictionary<string, string>
        {
            ["userId"] = user.Id.ToString(),
            ["tier"] = tier.ToString()
        };

        return await _paystack.InitializeAsync(user.Email, TierPlan.PriceCents(tier), metadata, callbackUrl, ct);
    }

    /// <summary>Verify a reference with Paystack and apply the upgrade if paid. Idempotent.</summary>
    public async Task<bool> VerifyAndApplyAsync(string reference, CancellationToken ct = default)
    {
        var result = await _paystack.VerifyAsync(reference, ct);
        if (!result.Success) return false;
        return await ApplyAsync(result, ct);
    }

    /// <summary>Apply a verified Paystack result (from /verify or webhook). Idempotent on reference.</summary>
    public async Task<bool> ApplyAsync(PaystackVerify result, CancellationToken ct = default)
    {
        if (!result.Success || string.IsNullOrEmpty(result.Reference)) return false;

        // Idempotency: a reference is only ever applied once.
        if (await _db.Payments.AnyAsync(p => p.Reference == result.Reference && p.Status == "success", ct))
            return true;

        if (result.Metadata is null
            || !result.Metadata.TryGetValue("userId", out var userIdRaw) || !Guid.TryParse(userIdRaw, out var userId)
            || !result.Metadata.TryGetValue("tier", out var tierRaw) || !Enum.TryParse<SubscriptionTier>(tierRaw, out var tier))
        {
            _logger.LogWarning("Paystack payment {Reference} missing/invalid metadata — cannot apply", result.Reference);
            return false;
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return false;

        // Extend from the later of now or current expiry (so re-subscribing stacks).
        var start = user.SubscriptionExpiresUtc.HasValue && user.SubscriptionExpiresUtc > DateTime.UtcNow
            ? user.SubscriptionExpiresUtc.Value
            : DateTime.UtcNow;

        user.Tier = tier;
        user.SubscriptionExpiresUtc = start.AddDays(TierPlan.SubscriptionDays);

        _db.Payments.Add(new Payment
        {
            UserId = userId,
            Reference = result.Reference,
            Tier = tier,
            AmountCents = result.AmountCents,
            Status = "success"
        });
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Applied {Tier} to user {UserId} until {Expiry} (ref {Reference})",
            tier, userId, user.SubscriptionExpiresUtc, result.Reference);
        return true;
    }
}
