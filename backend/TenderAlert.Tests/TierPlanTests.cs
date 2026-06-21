using System.Text.Json;
using TenderAlert.Application.Billing;
using TenderAlert.Domain.Entities;
using Xunit;

namespace TenderAlert.Tests;

public class TierPlanTests
{
    [Theory]
    [InlineData(SubscriptionTier.Starter, 49900)]
    [InlineData(SubscriptionTier.Pro, 149900)]
    [InlineData(SubscriptionTier.Enterprise, 299900)]
    [InlineData(SubscriptionTier.Free, 0)]
    public void PriceCents_matches_catalogue(SubscriptionTier tier, long expected)
        => Assert.Equal(expected, TierPlan.PriceCents(tier));

    [Theory]
    [InlineData(SubscriptionTier.Starter, true)]
    [InlineData(SubscriptionTier.Pro, true)]
    [InlineData(SubscriptionTier.Enterprise, false)] // not sold until compliance pack built
    [InlineData(SubscriptionTier.Free, false)]
    public void IsPurchasable_excludes_Enterprise_and_Free(SubscriptionTier tier, bool expected)
        => Assert.Equal(expected, TierPlan.IsPurchasable(tier));

    [Fact]
    public void Catalogue_lists_only_Starter_and_Pro()
    {
        // Anonymous projection lives in another assembly — inspect via serialized JSON.
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(TierPlan.Catalogue()));
        var tiers = doc.RootElement.EnumerateArray()
            .Select(e => e.GetProperty("tier").GetString())
            .ToArray();

        Assert.Equal(new[] { "Starter", "Pro" }, tiers);
        Assert.DoesNotContain("Enterprise", tiers);
    }
}
