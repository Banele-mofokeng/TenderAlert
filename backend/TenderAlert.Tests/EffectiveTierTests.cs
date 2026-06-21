using TenderAlert.Domain.Entities;
using Xunit;

namespace TenderAlert.Tests;

public class EffectiveTierTests
{
    [Fact]
    public void Free_user_is_Free()
    {
        var user = new User { Tier = SubscriptionTier.Free };
        Assert.Equal(SubscriptionTier.Free, user.EffectiveTier);
    }

    [Fact]
    public void Paid_with_future_expiry_keeps_tier()
    {
        var user = new User { Tier = SubscriptionTier.Pro, SubscriptionExpiresUtc = DateTime.UtcNow.AddDays(10) };
        Assert.Equal(SubscriptionTier.Pro, user.EffectiveTier);
    }

    [Fact]
    public void Paid_with_past_expiry_lapses_to_Free()
    {
        var user = new User { Tier = SubscriptionTier.Pro, SubscriptionExpiresUtc = DateTime.UtcNow.AddDays(-1) };
        Assert.Equal(SubscriptionTier.Free, user.EffectiveTier);
    }

    [Fact]
    public void Paid_with_null_expiry_lapses_to_Free()
    {
        // A paid tier with no expiry date is treated as lapsed, not perpetual.
        var user = new User { Tier = SubscriptionTier.Starter, SubscriptionExpiresUtc = null };
        Assert.Equal(SubscriptionTier.Free, user.EffectiveTier);
    }
}
