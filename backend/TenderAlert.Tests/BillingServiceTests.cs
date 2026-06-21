using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TenderAlert.Application.Interfaces;
using TenderAlert.Application.Services;
using TenderAlert.Domain.Entities;
using TenderAlert.Tests.TestSupport;
using Xunit;

namespace TenderAlert.Tests;

public class BillingServiceTests
{
    private static PaystackVerify Verify(Guid userId, SubscriptionTier tier, string reference, long amount = 149900)
        => new(true, "success", amount, reference, "user@test.com",
            new Dictionary<string, string> { ["userId"] = userId.ToString(), ["tier"] = tier.ToString() });

    [Fact]
    public async Task ApplyAsync_upgrades_user_and_records_payment()
    {
        using var db = TestDb.Create();
        var user = new User { Email = "u@test.com" };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var svc = new BillingService(db, new FakePaystackService(), NullLogger<BillingService>.Instance);
        var applied = await svc.ApplyAsync(Verify(user.Id, SubscriptionTier.Pro, "ref_1"));

        Assert.True(applied);
        var fresh = await db.Users.FindAsync(user.Id);
        Assert.Equal(SubscriptionTier.Pro, fresh!.Tier);
        Assert.NotNull(fresh.SubscriptionExpiresUtc);
        Assert.True(fresh.SubscriptionExpiresUtc > DateTime.UtcNow.AddDays(29));
        Assert.Equal(1, await db.Payments.CountAsync());
    }

    [Fact]
    public async Task ApplyAsync_is_idempotent_on_reference()
    {
        using var db = TestDb.Create();
        var user = new User { Email = "u@test.com" };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var svc = new BillingService(db, new FakePaystackService(), NullLogger<BillingService>.Instance);

        var first = await svc.ApplyAsync(Verify(user.Id, SubscriptionTier.Pro, "dupe"));
        var second = await svc.ApplyAsync(Verify(user.Id, SubscriptionTier.Pro, "dupe"));

        Assert.True(first);
        Assert.True(second);
        Assert.Equal(1, await db.Payments.CountAsync()); // applied once only
    }

    [Fact]
    public async Task ApplyAsync_rejects_missing_metadata()
    {
        using var db = TestDb.Create();
        var svc = new BillingService(db, new FakePaystackService(), NullLogger<BillingService>.Instance);

        var bad = new PaystackVerify(true, "success", 149900, "ref_x", "u@test.com", Metadata: null);
        Assert.False(await svc.ApplyAsync(bad));
        Assert.Equal(0, await db.Payments.CountAsync());
    }

    [Fact]
    public async Task ApplyAsync_stacks_on_existing_future_expiry()
    {
        using var db = TestDb.Create();
        var existingExpiry = DateTime.UtcNow.AddDays(10);
        var user = new User { Email = "u@test.com", Tier = SubscriptionTier.Pro, SubscriptionExpiresUtc = existingExpiry };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var svc = new BillingService(db, new FakePaystackService(), NullLogger<BillingService>.Instance);
        await svc.ApplyAsync(Verify(user.Id, SubscriptionTier.Pro, "ref_stack"));

        var fresh = await db.Users.FindAsync(user.Id);
        // New expiry extends from the existing future date, not "now".
        Assert.True(fresh!.SubscriptionExpiresUtc > existingExpiry.AddDays(29));
    }

    [Fact]
    public async Task CheckoutAsync_rejects_Enterprise()
    {
        using var db = TestDb.Create();
        var user = new User { Email = "u@test.com" };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var svc = new BillingService(db, new FakePaystackService(), NullLogger<BillingService>.Instance);
        var result = await svc.CheckoutAsync(user.Id, SubscriptionTier.Enterprise, "https://cb");

        Assert.False(result.Success);
    }

    [Fact]
    public async Task CheckoutAsync_starts_for_purchasable_tier()
    {
        using var db = TestDb.Create();
        var user = new User { Email = "u@test.com" };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var svc = new BillingService(db, new FakePaystackService(), NullLogger<BillingService>.Instance);
        var result = await svc.CheckoutAsync(user.Id, SubscriptionTier.Pro, "https://cb");

        Assert.True(result.Success);
        Assert.False(string.IsNullOrEmpty(result.AuthorizationUrl));
    }
}
