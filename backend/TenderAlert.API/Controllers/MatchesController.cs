using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TenderAlert.API.Auth;
using TenderAlert.Application.Interfaces;
using TenderAlert.Domain.Entities;

namespace TenderAlert.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class MatchesController : ControllerBase
{
    private readonly IAppDbContext _db;
    private readonly IBidDraftService _bidDrafts;
    public MatchesController(IAppDbContext db, IBidDraftService bidDrafts)
    {
        _db = db;
        _bidDrafts = bidDrafts;
    }

    /// <summary>Matches for a profile, best score first.</summary>
    [HttpGet("profile/{profileId:guid}")]
    public async Task<IActionResult> ForProfile(Guid profileId, [FromQuery] int minScore = 0)
    {
        var userId = User.GetUserId();
        var ownsProfile = await _db.SmmeProfiles.AnyAsync(p => p.Id == profileId && p.UserId == userId);
        if (!ownsProfile) return NotFound();

        var matches = await _db.TenderMatches
            .Where(m => m.SmmeProfileId == profileId && m.Score >= minScore)
            .Include(m => m.Tender)
            .OrderByDescending(m => m.Score)
            .Select(m => new
            {
                m.Id, m.Score, m.Reason, m.Status, m.AlertSent, m.CreatedUtc,
                Tender = new
                {
                    m.Tender.Id, m.Tender.Title, m.Tender.Province,
                    m.Tender.ProcuringEntityName, m.Tender.TenderPeriodEnd,
                    m.Tender.HasBriefingSession, m.Tender.BriefingCompulsory
                }
            })
            .ToListAsync();

        return Ok(matches);
    }

    public record StatusRequest(MatchStatus Status);

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] StatusRequest request)
    {
        var userId = User.GetUserId();
        var match = await _db.TenderMatches
            .FirstOrDefaultAsync(m => m.Id == id && m.SmmeProfile.UserId == userId);
        if (match is null) return NotFound();
        match.Status = request.Status;
        await _db.SaveChangesAsync();
        return Ok(match);
    }

    /// <summary>Return a previously generated bid draft, if any. Pro perk.</summary>
    [HttpGet("{id:guid}/draft")]
    public async Task<IActionResult> GetDraft(Guid id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (!await TierGuard.HasTierAsync(_db, userId, SubscriptionTier.Pro, ct))
            return StatusCode(StatusCodes.Status403Forbidden, "AI bid drafting is a Pro feature. Upgrade to unlock.");

        var match = await _db.TenderMatches
            .Where(m => m.Id == id && m.SmmeProfile.UserId == userId)
            .Select(m => new { m.Id, m.BidDraft, m.BidDraftedUtc })
            .FirstOrDefaultAsync(ct);
        if (match is null) return NotFound();

        return Ok(new { draft = match.BidDraft, draftedUtc = match.BidDraftedUtc });
    }

    /// <summary>Generate (or regenerate) an AI bid response draft for a match. Pro perk.</summary>
    [HttpPost("{id:guid}/draft")]
    public async Task<IActionResult> CreateDraft(Guid id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (!await TierGuard.HasTierAsync(_db, userId, SubscriptionTier.Pro, ct))
            return StatusCode(StatusCodes.Status403Forbidden, "AI bid drafting is a Pro feature. Upgrade to unlock.");

        var match = await _db.TenderMatches
            .Include(m => m.Tender)
            .Include(m => m.SmmeProfile)
            .FirstOrDefaultAsync(m => m.Id == id && m.SmmeProfile.UserId == userId, ct);
        if (match is null) return NotFound();

        var draft = await _bidDrafts.DraftAsync(match.Tender, match.SmmeProfile, ct);
        if (draft is null)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, "Could not generate a draft right now. Try again shortly.");

        match.BidDraft = draft;
        match.BidDraftedUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(new { draft = match.BidDraft, draftedUtc = match.BidDraftedUtc });
    }
}
