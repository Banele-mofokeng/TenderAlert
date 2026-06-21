using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TenderAlert.Application.Interfaces;
using TenderAlert.Domain.Entities;

namespace TenderAlert.Application.Services;

/// <summary>
/// Handles inbound WhatsApp messages (Evolution webhook). Implements the opt-out
/// keywords required for POPIA / messaging compliance plus a couple of convenience commands.
/// </summary>
public class WhatsAppInboundService
{
    private readonly IAppDbContext _db;
    private readonly IWhatsAppService _whatsApp;
    private readonly ILogger<WhatsAppInboundService> _logger;

    public WhatsAppInboundService(IAppDbContext db, IWhatsAppService whatsApp, ILogger<WhatsAppInboundService> logger)
    {
        _db = db;
        _whatsApp = whatsApp;
        _logger = logger;
    }

    public async Task ProcessAsync(string rawNumber, string? text, CancellationToken ct = default)
    {
        var number = NormalizeNumber(rawNumber);
        if (string.IsNullOrEmpty(number) || string.IsNullOrWhiteSpace(text)) return;

        var command = text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)[0].ToUpperInvariant();

        var profiles = await _db.SmmeProfiles
            .Where(p => p.WhatsAppNumber != null)
            .ToListAsync(ct);
        var matched = profiles.Where(p => NormalizeNumber(p.WhatsAppNumber) == number).ToList();

        switch (command)
        {
            case "STOP":
            case "UNSUBSCRIBE":
            case "CANCEL":
            case "OPTOUT":
                await OptOutAsync(number, matched, ct);
                break;

            case "START":
            case "RESUME":
            case "SUBSCRIBE":
                await OptInAsync(number, matched, ct);
                break;

            case "VIEW":
                await SendLatestMatchAsync(number, matched, ct);
                break;

            default:
                await _whatsApp.SendTextAsync(number,
                    "Commands: *STOP* to pause alerts, *START* to resume, *VIEW* for your latest match.", ct);
                break;
        }
    }

    private async Task OptOutAsync(string number, List<SmmeProfile> profiles, CancellationToken ct)
    {
        foreach (var p in profiles) p.AlertsEnabled = false;
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Opt-out: disabled alerts for {Count} profile(s) on {Number}", profiles.Count, number);

        await _whatsApp.SendTextAsync(number,
            "✅ You've been unsubscribed. You will no longer receive tender alerts. Reply *START* to resume anytime.", ct);
    }

    private async Task OptInAsync(string number, List<SmmeProfile> profiles, CancellationToken ct)
    {
        if (profiles.Count == 0)
        {
            await _whatsApp.SendTextAsync(number,
                "We couldn't find a profile for this number. Sign up at TenderAlert to start receiving alerts.", ct);
            return;
        }

        foreach (var p in profiles) p.AlertsEnabled = true;
        await _db.SaveChangesAsync(ct);
        await _whatsApp.SendTextAsync(number, "🔔 Alerts resumed. You're back on.", ct);
    }

    private async Task SendLatestMatchAsync(string number, List<SmmeProfile> profiles, CancellationToken ct)
    {
        if (profiles.Count == 0)
        {
            await _whatsApp.SendTextAsync(number, "No profile found for this number.", ct);
            return;
        }

        var profileIds = profiles.Select(p => p.Id).ToList();
        var match = await _db.TenderMatches
            .Include(m => m.Tender)
            .Where(m => profileIds.Contains(m.SmmeProfileId))
            .OrderByDescending(m => m.CreatedUtc)
            .FirstOrDefaultAsync(ct);

        if (match is null)
        {
            await _whatsApp.SendTextAsync(number, "No matches yet. We'll alert you as soon as one lands.", ct);
            return;
        }

        if (match.Status == MatchStatus.New)
        {
            match.Status = MatchStatus.Viewed;
            await _db.SaveChangesAsync(ct);
        }

        var t = match.Tender;
        var closing = t.TenderPeriodEnd?.ToString("dd MMM yyyy") ?? "Not specified";
        var contact = string.IsNullOrWhiteSpace(t.ContactEmail) ? t.ContactPhone : t.ContactEmail;

        await _whatsApp.SendTextAsync(number, $"""
*{t.Title}*

🏢 {t.ProcuringEntityName ?? t.BuyerName}
📍 {t.Province ?? "National"}
⏰ Closes: {closing}
📞 {contact ?? "See tender documents"}

💡 {match.Reason}
""", ct);
    }

    /// <summary>Reduce a JID ("27821234567@s.whatsapp.net") or E.164 to bare digits.</summary>
    private static string NormalizeNumber(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var at = value.IndexOf('@');
        if (at >= 0) value = value[..at];
        return new string(value.Where(char.IsDigit).ToArray());
    }
}
