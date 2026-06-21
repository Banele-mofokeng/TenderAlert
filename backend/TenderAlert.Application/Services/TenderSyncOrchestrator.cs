using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using TenderAlert.Application.DTOs.Ocds;
using TenderAlert.Application.Interfaces;
using TenderAlert.Domain.Entities;

namespace TenderAlert.Application.Services;

/// <summary>
/// Pulls delta releases from the eTenders OCDS API and upserts tenders by ocid.
/// Called by the background sync service on a schedule.
/// </summary>
public class TenderSyncOrchestrator
{
    private readonly IAppDbContext _db;
    private readonly IEtendersClient _client;
    private readonly ILogger<TenderSyncOrchestrator> _logger;
    private const int PageSize = 500;

    public TenderSyncOrchestrator(IAppDbContext db, IEtendersClient client, ILogger<TenderSyncOrchestrator> logger)
    {
        _db = db;
        _client = client;
        _logger = logger;
    }

    public async Task<SyncRun> RunAsync(CancellationToken ct = default)
    {
        var run = new SyncRun();
        _db.SyncRuns.Add(run);

        try
        {
            // Delta sync: from last successful run (minus 1h overlap buffer), else last 7 days.
            var lastSuccess = await _db.SyncRuns
                .Where(r => r.Success)
                .OrderByDescending(r => r.CompletedUtc)
                .Select(r => r.CompletedUtc)
                .FirstOrDefaultAsync(ct);

            var dateFrom = lastSuccess?.AddHours(-1) ?? DateTime.UtcNow.AddDays(-7);
            var dateTo = DateTime.UtcNow;

            int page = 1;
            while (!ct.IsCancellationRequested)
            {
                var package = await _client.GetReleasesAsync(dateFrom, dateTo, page, PageSize, ct);
                var releases = package?.Releases;
                if (releases is null || releases.Count == 0) break;

                run.ReleasesFetched += releases.Count;

                foreach (var release in releases)
                {
                    if (string.IsNullOrWhiteSpace(release.Ocid) || release.Tender is null) continue;
                    await UpsertTenderAsync(release, ct);
                    run.TendersUpserted++;
                }

                await _db.SaveChangesAsync(ct);

                if (releases.Count < PageSize) break; // last page
                page++;
            }

            run.Success = true;
        }
        catch (Exception ex)
        {
            run.Success = false;
            run.Error = ex.Message;
            _logger.LogError(ex, "Tender sync failed");
        }
        finally
        {
            run.CompletedUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }

        return run;
    }

    private async Task UpsertTenderAsync(OcdsRelease release, CancellationToken ct)
    {
        var t = release.Tender!;
        var existing = await _db.Tenders.FirstOrDefaultAsync(x => x.Ocid == release.Ocid, ct);
        var tender = existing ?? new Tender { Ocid = release.Ocid! };

        tender.Title = t.Title ?? tender.Title;
        tender.Description = t.Description;
        tender.Category = t.Category;
        tender.MainProcurementCategory = t.MainProcurementCategory;
        tender.Province = t.Province;
        tender.DeliveryLocation = t.DeliveryLocation;
        tender.EligibilityCriteria = t.EligibilityCriteria;
        tender.SpecialConditions = t.SpecialConditions;
        tender.ProcuringEntityName = t.ProcuringEntity?.Name;
        tender.BuyerName = release.Buyer?.Name;
        tender.Status = t.Status;
        tender.EstimatedValue = t.Value is null ? null : (decimal)t.Value.Amount;
        tender.Currency = t.Value?.Currency;
        tender.TenderPeriodStart = ParseDate(t.TenderPeriod?.StartDate);
        tender.TenderPeriodEnd = ParseDate(t.TenderPeriod?.EndDate);
        tender.HasBriefingSession = t.BriefingSession?.IsSession ?? false;
        tender.BriefingCompulsory = t.BriefingSession?.Compulsory ?? false;
        tender.BriefingDate = ParseDate(t.BriefingSession?.Date);
        tender.BriefingVenue = t.BriefingSession?.Venue;
        tender.ContactName = t.ContactPerson?.Name;
        tender.ContactEmail = t.ContactPerson?.Email;
        tender.ContactPhone = t.ContactPerson?.TelephoneNumber;
        tender.DocumentsJson = t.Documents is null ? null : JsonSerializer.Serialize(t.Documents);
        tender.LastUpdatedUtc = DateTime.UtcNow;

        if (existing is null) _db.Tenders.Add(tender);
    }

    private static DateTime? ParseDate(string? value)
        => DateTime.TryParse(value, out var d) ? d.ToUniversalTime() : null;
}
