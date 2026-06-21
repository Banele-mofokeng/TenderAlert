using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TenderAlert.Application.Services;
using TenderAlert.Domain.Entities;
using TenderAlert.Tests.TestSupport;
using Xunit;

namespace TenderAlert.Tests;

public class MatchingOrchestratorTests
{
    private static User SeedUser(Infrastructure.Persistence.AppDbContext db, SubscriptionTier tier)
    {
        var user = new User
        {
            Email = $"{Guid.NewGuid():N}@test.com",
            Tier = tier,
            SubscriptionExpiresUtc = tier == SubscriptionTier.Free ? null : DateTime.UtcNow.AddDays(30)
        };
        db.Users.Add(user);
        return user;
    }

    private static SmmeProfile SeedProfile(Infrastructure.Persistence.AppDbContext db, User user, string company)
    {
        var p = new SmmeProfile
        {
            UserId = user.Id,
            CompanyName = company,
            CapabilityStatement = "plumbing and civil works",
            Keywords = "plumbing",
            Provinces = "Gauteng",
            WhatsAppNumber = "27821234567",
            AlertThreshold = 65,
            AlertsEnabled = true
        };
        db.SmmeProfiles.Add(p);
        return p;
    }

    private static Tender SeedOpenTender(Infrastructure.Persistence.AppDbContext db)
    {
        var t = new Tender
        {
            Ocid = $"ocid-{Guid.NewGuid():N}",
            Title = "Plumbing services for municipal buildings",
            Description = "Plumbing maintenance",
            Province = "Gauteng",
            TenderPeriodEnd = DateTime.UtcNow.AddDays(14),
            LastUpdatedUtc = DateTime.UtcNow
        };
        db.Tenders.Add(t);
        return t;
    }

    [Fact]
    public async Task Free_tier_under_cap_sends_alert()
    {
        using var db = TestDb.Create();
        var user = SeedUser(db, SubscriptionTier.Free);
        SeedProfile(db, user, "FreeCo");
        SeedOpenTender(db);
        await db.SaveChangesAsync();

        var wa = new FakeWhatsAppService(delivered: true);
        var sut = new MatchingOrchestrator(db, new FakeMatchingService(90), wa, NullLogger<MatchingOrchestrator>.Instance);

        await sut.MatchNewTendersAsync();

        Assert.Single(wa.Sent);
        Assert.Equal(1, await db.TenderMatches.CountAsync());
    }

    [Fact]
    public async Task Free_tier_over_cap_sends_nothing()
    {
        using var db = TestDb.Create();
        var user = SeedUser(db, SubscriptionTier.Free);
        var profile = SeedProfile(db, user, "FreeCo");
        SeedOpenTender(db);
        // Already hit the 5/month free cap.
        for (var i = 0; i < 5; i++)
            db.AlertLogs.Add(new AlertLog { SmmeProfileId = profile.Id, Delivered = true, SentUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var wa = new FakeWhatsAppService();
        var matcher = new FakeMatchingService(90);
        var sut = new MatchingOrchestrator(db, matcher, wa, NullLogger<MatchingOrchestrator>.Instance);

        await sut.MatchNewTendersAsync();

        Assert.Empty(wa.Sent);                 // no alert sent
        Assert.Empty(matcher.ScoredProfiles);  // skipped before spending an LLM call
    }

    [Fact]
    public async Task Paid_tier_ignores_free_cap()
    {
        using var db = TestDb.Create();
        var user = SeedUser(db, SubscriptionTier.Pro);
        var profile = SeedProfile(db, user, "ProCo");
        SeedOpenTender(db);
        for (var i = 0; i < 20; i++)
            db.AlertLogs.Add(new AlertLog { SmmeProfileId = profile.Id, Delivered = true, SentUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var wa = new FakeWhatsAppService(delivered: true);
        var sut = new MatchingOrchestrator(db, new FakeMatchingService(90), wa, NullLogger<MatchingOrchestrator>.Instance);

        await sut.MatchNewTendersAsync();

        Assert.Single(wa.Sent); // paid: no monthly cap
    }

    [Fact]
    public async Task Priority_matching_scores_paid_profiles_first()
    {
        using var db = TestDb.Create();
        var freeUser = SeedUser(db, SubscriptionTier.Free);
        var proUser = SeedUser(db, SubscriptionTier.Pro);
        SeedProfile(db, freeUser, "FreeCo");
        SeedProfile(db, proUser, "PaidCo");
        SeedOpenTender(db);
        await db.SaveChangesAsync();

        var matcher = new FakeMatchingService(90);
        var sut = new MatchingOrchestrator(db, matcher, new FakeWhatsAppService(), NullLogger<MatchingOrchestrator>.Instance);

        await sut.MatchNewTendersAsync();

        Assert.Equal("PaidCo", matcher.ScoredProfiles.First());
    }

    [Fact]
    public async Task Closed_tender_is_not_matched()
    {
        using var db = TestDb.Create();
        var user = SeedUser(db, SubscriptionTier.Pro);
        SeedProfile(db, user, "ProCo");
        var t = SeedOpenTender(db);
        t.TenderPeriodEnd = DateTime.UtcNow.AddDays(-1); // already closed
        await db.SaveChangesAsync();

        var wa = new FakeWhatsAppService();
        var matcher = new FakeMatchingService(90);
        var sut = new MatchingOrchestrator(db, matcher, wa, NullLogger<MatchingOrchestrator>.Instance);

        await sut.MatchNewTendersAsync();

        Assert.Equal(0, await db.TenderMatches.CountAsync());
        Assert.Empty(wa.Sent);
    }
}
