using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TenderAlert.Application.Interfaces;
using TenderAlert.Domain.Entities;

namespace TenderAlert.API.Controllers;

/// <summary>Operational dashboard data — admin-only monitoring snapshot.</summary>
[Authorize(Roles = nameof(UserRole.Admin))]
[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly IAppDbContext _db;
    private readonly ILlmBudget _budget;

    public AdminController(IAppDbContext db, ILlmBudget budget)
    {
        _db = db;
        _budget = budget;
    }

    [HttpGet("status")]
    public async Task<IActionResult> Status(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var lastSync = await _db.SyncRuns
            .OrderByDescending(r => r.StartedUtc)
            .Select(r => new { r.StartedUtc, r.CompletedUtc, r.Success, r.ReleasesFetched, r.TendersUpserted, r.Error })
            .FirstOrDefaultAsync(ct);

        return Ok(new
        {
            timeUtc = now,
            counts = new
            {
                users = await _db.Users.CountAsync(ct),
                profiles = await _db.SmmeProfiles.CountAsync(ct),
                activeProfiles = await _db.SmmeProfiles.CountAsync(p => p.AlertsEnabled, ct),
                tenders = await _db.Tenders.CountAsync(ct),
                openTenders = await _db.Tenders.CountAsync(t => t.TenderPeriodEnd == null || t.TenderPeriodEnd > now, ct),
                matches = await _db.TenderMatches.CountAsync(ct),
            },
            alerts = new
            {
                sentThisMonth = await _db.AlertLogs.CountAsync(a => a.SentUtc >= monthStart && a.Delivered, ct),
                failedThisMonth = await _db.AlertLogs.CountAsync(a => a.SentUtc >= monthStart && !a.Delivered, ct),
            },
            billing = new
            {
                paidSubscribers = await _db.Users.CountAsync(
                    u => u.Tier != SubscriptionTier.Free && u.SubscriptionExpiresUtc != null && u.SubscriptionExpiresUtc > now, ct),
                paymentsThisMonth = await _db.Payments.CountAsync(p => p.CreatedUtc >= monthStart && p.Status == "success", ct),
                revenueCentsThisMonth = await _db.Payments
                    .Where(p => p.CreatedUtc >= monthStart && p.Status == "success")
                    .SumAsync(p => (long?)p.AmountCents, ct) ?? 0,
            },
            llmBudgetRemaining = _budget.Remaining,
            lastSync,
        });
    }
}
