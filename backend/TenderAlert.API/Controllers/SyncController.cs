using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TenderAlert.Application.Interfaces;
using TenderAlert.Application.Services;
using TenderAlert.Domain.Entities;

namespace TenderAlert.API.Controllers;

[Authorize(Roles = nameof(UserRole.Admin))]
[ApiController]
[Route("api/[controller]")]
public class SyncController : ControllerBase
{
    private readonly IAppDbContext _db;
    private readonly TenderSyncOrchestrator _sync;
    private readonly MatchingOrchestrator _matching;

    public SyncController(IAppDbContext db, TenderSyncOrchestrator sync, MatchingOrchestrator matching)
    {
        _db = db;
        _sync = sync;
        _matching = matching;
    }

    /// <summary>Manually trigger a sync + matching run (useful for the data quality check).</summary>
    [HttpPost("run")]
    public async Task<IActionResult> Run(CancellationToken ct)
    {
        var run = await _sync.RunAsync(ct);
        await _matching.MatchNewTendersAsync(ct);
        return Ok(run);
    }

    /// <summary>Recent sync history.</summary>
    [HttpGet("history")]
    public async Task<IActionResult> History() =>
        Ok(await _db.SyncRuns.OrderByDescending(r => r.StartedUtc).Take(20).ToListAsync());
}
