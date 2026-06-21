using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TenderAlert.Application.Interfaces;
using TenderAlert.Domain.Entities;

namespace TenderAlert.Application.Services;

/// <summary>
/// Matches newly synced tenders against all active profiles and sends WhatsApp alerts
/// for matches above each profile's threshold. Also backfills new profiles against the
/// existing open-tender pool and sends "closing soon" reminders.
/// </summary>
public class MatchingOrchestrator
{
    private readonly IAppDbContext _db;
    private readonly IMatchingService _matcher;
    private readonly IWhatsAppService _whatsApp;
    private readonly ILogger<MatchingOrchestrator> _logger;

    private const int FreeTierMonthlyAlertCap = 5;
    private const int ReminderDaysBeforeClose = 3;

    public MatchingOrchestrator(IAppDbContext db, IMatchingService matcher, IWhatsAppService whatsApp, ILogger<MatchingOrchestrator> logger)
    {
        _db = db;
        _matcher = matcher;
        _whatsApp = whatsApp;
        _logger = logger;
    }

    public async Task MatchNewTendersAsync(CancellationToken ct = default)
    {
        var profiles = await _db.SmmeProfiles
            .Include(p => p.User)
            .Where(p => p.AlertsEnabled)
            .ToListAsync(ct);
        if (profiles.Count == 0) return;

        // Priority matching (paid perk): score higher-tier accounts first so that when the
        // daily LLM budget is tight, paying customers get their matches before free users.
        // EffectiveTier is computed in-memory, so order the materialised list.
        profiles = profiles
            .OrderByDescending(p => (int)EffectiveTier(p))
            .ThenBy(p => p.CreatedUtc)
            .ToList();

        // Tenders updated in the last 2 hours that are still biddable.
        var cutoff = DateTime.UtcNow.AddHours(-2);
        var newTenders = await _db.Tenders
            .Where(t => t.LastUpdatedUtc >= cutoff)
            .ToListAsync(ct);

        foreach (var profile in profiles)
        {
            // Free tier: once the monthly alert budget is spent, stop scoring entirely —
            // no point paying for LLM calls that can't produce an alert.
            if (await AlertBudgetExhaustedAsync(profile, ct)) continue;

            foreach (var tender in newTenders)
            {
                if (ct.IsCancellationRequested) return;
                await ScoreAndMaybeAlertAsync(tender, profile, ct);
            }
        }
    }

    /// <summary>
    /// Cold-start backfill: score one profile against the whole open-tender pool.
    /// Called when a profile is created or its matching inputs change, so a new
    /// subscriber sees matches immediately instead of waiting for fresh tenders.
    /// </summary>
    public async Task BackfillProfileAsync(Guid profileId, CancellationToken ct = default)
    {
        var profile = await _db.SmmeProfiles
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == profileId && p.AlertsEnabled, ct);
        if (profile is null) return;
        if (await AlertBudgetExhaustedAsync(profile, ct)) return;

        var openTenders = await _db.Tenders
            .Where(t => t.TenderPeriodEnd == null || t.TenderPeriodEnd > DateTime.UtcNow)
            .ToListAsync(ct);

        foreach (var tender in openTenders)
        {
            if (ct.IsCancellationRequested) return;
            await ScoreAndMaybeAlertAsync(tender, profile, ct);
        }
    }

    /// <summary>
    /// Nudge subscribers about matched tenders closing within the reminder window so a
    /// hot lead doesn't lapse silently. One reminder per match.
    /// </summary>
    public async Task SendClosingRemindersAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var window = now.AddDays(ReminderDaysBeforeClose);

        var dueMatches = await _db.TenderMatches
            .Include(m => m.Tender)
            .Include(m => m.SmmeProfile).ThenInclude(p => p.User)
            .Where(m => m.AlertSent && m.ReminderSentUtc == null
                && m.SmmeProfile.AlertsEnabled
                && m.Tender.TenderPeriodEnd != null
                && m.Tender.TenderPeriodEnd > now
                && m.Tender.TenderPeriodEnd <= window)
            .ToListAsync(ct);

        foreach (var match in dueMatches)
        {
            if (ct.IsCancellationRequested) return;

            var profile = match.SmmeProfile;
            var tender = match.Tender;
            if (!IsBiddable(tender)) continue;

            if (EffectiveTier(profile) == SubscriptionTier.Free && await RemainingFreeAlertsAsync(profile, ct) <= 0)
                continue;

            var delivered = await _whatsApp.SendTextAsync(profile.WhatsAppNumber, BuildReminderMessage(tender, match), ct);
            match.ReminderSentUtc = delivered ? now : null;

            _db.AlertLogs.Add(new AlertLog
            {
                SmmeProfileId = profile.Id,
                TenderMatchId = match.Id,
                Delivered = delivered,
                Error = delivered ? null : "Reminder send failed"
            });
            await _db.SaveChangesAsync(ct);
        }
    }

    private async Task ScoreAndMaybeAlertAsync(Tender tender, SmmeProfile profile, CancellationToken ct)
    {
        // Skip dead leads: closed tenders, and tenders whose compulsory briefing has already passed.
        if (!IsBiddable(tender)) return;

        var alreadyMatched = await _db.TenderMatches
            .AnyAsync(m => m.TenderId == tender.Id && m.SmmeProfileId == profile.Id, ct);
        if (alreadyMatched) return;

        // Cheap pre-filter before spending an LLM call:
        if (!PassesPreFilter(tender, profile)) return;

        var result = await _matcher.ScoreAsync(tender, profile, ct);

        // Only store matches worth showing — below 40 is noise
        if (result.Score < 40) return;

        var match = new TenderMatch
        {
            TenderId = tender.Id,
            SmmeProfileId = profile.Id,
            Score = result.Score,
            Reason = result.Reason
        };
        _db.TenderMatches.Add(match);
        await _db.SaveChangesAsync(ct);

        if (result.Score >= profile.AlertThreshold)
            await TrySendAlertAsync(tender, profile, match, ct);
    }

    /// <summary>Open for bids, and not blocked by a compulsory briefing that has already passed.</summary>
    private static bool IsBiddable(Tender tender)
    {
        var open = tender.TenderPeriodEnd == null || tender.TenderPeriodEnd > DateTime.UtcNow;
        var briefingLockedOut = tender.HasBriefingSession
            && tender.BriefingCompulsory
            && tender.BriefingDate.HasValue
            && tender.BriefingDate.Value < DateTime.UtcNow;
        return open && !briefingLockedOut;
    }

    /// <summary>Keyword/province/value gate so we don't LLM-score obviously irrelevant tenders.</summary>
    private static bool PassesPreFilter(Tender tender, SmmeProfile profile)
    {
        // Province filter (empty profile provinces = national). National tenders are
        // deliverable anywhere, so they always pass the province gate.
        if (!string.IsNullOrWhiteSpace(profile.Provinces) && !string.IsNullOrWhiteSpace(tender.Province))
        {
            var tenderIsNational =
                tender.Province.Contains("National", StringComparison.OrdinalIgnoreCase) ||
                tender.Province.Contains("All", StringComparison.OrdinalIgnoreCase);

            if (!tenderIsNational)
            {
                var provinces = profile.Provinces.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                var matchesProvince = provinces.Any(p =>
                    tender.Province.Contains(p, StringComparison.OrdinalIgnoreCase) ||
                    p.Equals("National", StringComparison.OrdinalIgnoreCase));
                if (!matchesProvince) return false;
            }
        }

        // Value band filter — skip if value unknown or zero (eTenders often omits value)
        if (tender.EstimatedValue.HasValue && tender.EstimatedValue > 0)
        {
            if (profile.MinContractValue.HasValue && tender.EstimatedValue < profile.MinContractValue) return false;
            if (profile.MaxContractValue.HasValue && tender.EstimatedValue > profile.MaxContractValue) return false;
        }

        // Keyword filter — also search capability statement words so matching works
        // even when the Keywords field contains free-form text
        var keywords = profile.Keywords
            .Split(new[] { ',', ';' }, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Concat(profile.CapabilityStatement
                .Split(' ', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length >= 5))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (keywords.Count == 0) return true;

        var haystack = $"{tender.Title} {tender.Description} {tender.Category} {tender.MainProcurementCategory}";
        return keywords.Any(k => haystack.Contains(k, StringComparison.OrdinalIgnoreCase));
    }

    private async Task TrySendAlertAsync(Tender tender, SmmeProfile profile, TenderMatch match, CancellationToken ct)
    {
        // Free tier cap
        if (EffectiveTier(profile) == SubscriptionTier.Free && await RemainingFreeAlertsAsync(profile, ct) <= 0)
        {
            _logger.LogInformation("Free tier cap reached for {Profile}", profile.CompanyName);
            return;
        }

        var message = BuildAlertMessage(tender, match);
        var delivered = await _whatsApp.SendTextAsync(profile.WhatsAppNumber, message, ct);

        match.AlertSent = delivered;
        match.AlertSentUtc = delivered ? DateTime.UtcNow : null;

        _db.AlertLogs.Add(new AlertLog
        {
            SmmeProfileId = profile.Id,
            TenderMatchId = match.Id,
            Delivered = delivered,
            Error = delivered ? null : "Send failed"
        });
        await _db.SaveChangesAsync(ct);
    }

    private async Task<bool> AlertBudgetExhaustedAsync(SmmeProfile profile, CancellationToken ct)
    {
        if (EffectiveTier(profile) != SubscriptionTier.Free) return false;
        return await RemainingFreeAlertsAsync(profile, ct) <= 0;
    }

    /// <summary>Plan in force for the profile's owning account (Free if no owner / lapsed).</summary>
    private static SubscriptionTier EffectiveTier(SmmeProfile profile)
        => profile.User?.EffectiveTier ?? SubscriptionTier.Free;

    private async Task<int> RemainingFreeAlertsAsync(SmmeProfile profile, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var sentThisMonth = await _db.AlertLogs
            .CountAsync(a => a.SmmeProfileId == profile.Id && a.SentUtc >= monthStart && a.Delivered, ct);
        return FreeTierMonthlyAlertCap - sentThisMonth;
    }

    private static string BuildAlertMessage(Tender tender, TenderMatch match)
    {
        var closing = tender.TenderPeriodEnd?.ToString("dd MMM yyyy") ?? "Not specified";
        var briefing = tender.HasBriefingSession
            ? $"\n📋 Briefing: {tender.BriefingDate:dd MMM yyyy} {(tender.BriefingCompulsory ? "(COMPULSORY)" : "")} at {tender.BriefingVenue}"
            : string.Empty;

        return $"""
🔔 *New Tender Match ({match.Score}% fit)*

*{tender.Title}*

🏢 {tender.ProcuringEntityName ?? tender.BuyerName}
📍 {tender.Province ?? "National"}
⏰ Closes: {closing}{briefing}

💡 {match.Reason}

Reply VIEW for details or STOP to pause alerts.
""";
    }

    private static string BuildReminderMessage(Tender tender, TenderMatch match)
    {
        var daysLeft = tender.TenderPeriodEnd.HasValue
            ? Math.Max(0, (int)Math.Ceiling((tender.TenderPeriodEnd.Value - DateTime.UtcNow).TotalDays))
            : 0;
        var closing = tender.TenderPeriodEnd?.ToString("dd MMM yyyy") ?? "soon";

        return $"""
⏳ *Closing soon — {daysLeft} day(s) left*

*{tender.Title}*

🏢 {tender.ProcuringEntityName ?? tender.BuyerName}
📍 {tender.Province ?? "National"}
⏰ Closes: {closing}

You matched this tender at {match.Score}%. Don't miss the deadline.

Reply VIEW for details or STOP to pause alerts.
""";
    }
}
