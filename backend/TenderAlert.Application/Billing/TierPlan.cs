using TenderAlert.Domain.Entities;

namespace TenderAlert.Application.Billing;

/// <summary>Pricing + duration for paid plans. Prices in ZAR cents.</summary>
public static class TierPlan
{
    public const int SubscriptionDays = 30;

    public static long PriceCents(SubscriptionTier tier) => tier switch
    {
        SubscriptionTier.Starter => 49_900,      // R499
        SubscriptionTier.Pro => 149_900,         // R1499
        SubscriptionTier.Enterprise => 299_900,  // R2999
        _ => 0
    };

    public static bool IsPaid(SubscriptionTier tier) => PriceCents(tier) > 0;

    /// <summary>
    /// Plans a customer can actually buy today. Enterprise is intentionally excluded —
    /// its perks (compliance-pack assembly) are not built yet, so it is not sold.
    /// </summary>
    public static bool IsPurchasable(SubscriptionTier tier) =>
        tier is SubscriptionTier.Starter or SubscriptionTier.Pro;

    public static IEnumerable<object> Catalogue() =>
        new[] { SubscriptionTier.Starter, SubscriptionTier.Pro }
            .Select(t => new { tier = t.ToString(), priceCents = PriceCents(t), priceRand = PriceCents(t) / 100m });
}
