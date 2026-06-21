using TenderAlert.API.Auth;
using TenderAlert.Domain.Entities;
using TenderAlert.Tests.TestSupport;
using Xunit;

namespace TenderAlert.Tests;

public class TierGuardTests
{
    private static async Task<Guid> SeedUser(Infrastructure.Persistence.AppDbContext db, SubscriptionTier tier, DateTime? expiry)
    {
        var user = new User { Email = "u@test.com", Tier = tier, SubscriptionExpiresUtc = expiry };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user.Id;
    }

    [Fact]
    public async Task Pro_user_passes_Pro_gate()
    {
        using var db = TestDb.Create();
        var id = await SeedUser(db, SubscriptionTier.Pro, DateTime.UtcNow.AddDays(10));
        Assert.True(await TierGuard.HasTierAsync(db, id, SubscriptionTier.Pro));
    }

    [Fact]
    public async Task Free_user_fails_Pro_gate()
    {
        using var db = TestDb.Create();
        var id = await SeedUser(db, SubscriptionTier.Free, null);
        Assert.False(await TierGuard.HasTierAsync(db, id, SubscriptionTier.Pro));
    }

    [Fact]
    public async Task Lapsed_Pro_user_fails_Pro_gate()
    {
        using var db = TestDb.Create();
        var id = await SeedUser(db, SubscriptionTier.Pro, DateTime.UtcNow.AddDays(-1));
        Assert.False(await TierGuard.HasTierAsync(db, id, SubscriptionTier.Pro));
    }

    [Fact]
    public async Task Pro_user_passes_lower_Starter_gate()
    {
        using var db = TestDb.Create();
        var id = await SeedUser(db, SubscriptionTier.Pro, DateTime.UtcNow.AddDays(10));
        Assert.True(await TierGuard.HasTierAsync(db, id, SubscriptionTier.Starter));
    }

    [Fact]
    public async Task Unknown_user_fails_gate()
    {
        using var db = TestDb.Create();
        Assert.False(await TierGuard.HasTierAsync(db, Guid.NewGuid(), SubscriptionTier.Pro));
    }
}
