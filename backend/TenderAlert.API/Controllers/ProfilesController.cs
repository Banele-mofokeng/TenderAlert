using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TenderAlert.API.Auth;
using TenderAlert.Application.Interfaces;
using TenderAlert.Application.Services;
using TenderAlert.Domain.Entities;

namespace TenderAlert.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ProfilesController : ControllerBase
{
    private readonly IAppDbContext _db;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ProfilesController> _logger;

    public ProfilesController(IAppDbContext db, IServiceScopeFactory scopeFactory, ILogger<ProfilesController> logger)
    {
        _db = db;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <summary>
    /// Fire-and-forget cold-start backfill: scores the profile against the open-tender
    /// pool in its own DI scope so a new/edited subscriber gets matches without waiting
    /// for the next sync, and without blocking the HTTP request on LLM calls.
    /// </summary>
    private void QueueBackfill(Guid profileId)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var matching = scope.ServiceProvider.GetRequiredService<MatchingOrchestrator>();
                await matching.BackfillProfileAsync(profileId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Backfill failed for profile {ProfileId}", profileId);
            }
        });
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var userId = User.GetUserId();
        return Ok(await _db.SmmeProfiles
            .Where(p => p.UserId == userId)
            .OrderBy(p => p.CompanyName)
            .ToListAsync());
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var userId = User.GetUserId();
        var profile = await _db.SmmeProfiles.FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);
        return profile is null ? NotFound() : Ok(profile);
    }

    public record ProfileRequest(
        [Required, StringLength(300)] string CompanyName,
        [StringLength(50)] string? RegistrationNumber,
        [StringLength(50)] string? CsdNumber,
        [StringLength(20)] string? CidbGrading,
        [StringLength(20)] string? BbbeeLevel,
        [Required, StringLength(4000, MinimumLength = 10)] string CapabilityStatement,
        [StringLength(1000)] string Keywords,
        [StringLength(500)] string Provinces,
        [Range(0, 1_000_000_000)] decimal? MinContractValue,
        [Range(0, 1_000_000_000)] decimal? MaxContractValue,
        [Required, RegularExpression(@"^\d{8,15}$", ErrorMessage = "WhatsApp number must be 8–15 digits, no '+' (e.g. 27821234567).")] string WhatsAppNumber,
        [EmailAddress, StringLength(320)] string? Email,
        [Range(0, 100)] int AlertThreshold) : IValidatableObject
    {
        public IEnumerable<ValidationResult> Validate(ValidationContext _)
        {
            if (MinContractValue.HasValue && MaxContractValue.HasValue && MinContractValue > MaxContractValue)
                yield return new ValidationResult(
                    "MinContractValue cannot exceed MaxContractValue.",
                    new[] { nameof(MinContractValue), nameof(MaxContractValue) });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ProfileRequest request)
    {
        var profile = new SmmeProfile
        {
            UserId = User.GetUserId(),
            CompanyName = request.CompanyName,
            RegistrationNumber = request.RegistrationNumber,
            CsdNumber = request.CsdNumber,
            CidbGrading = request.CidbGrading,
            BbbeeLevel = request.BbbeeLevel,
            CapabilityStatement = request.CapabilityStatement,
            Keywords = request.Keywords,
            Provinces = request.Provinces,
            MinContractValue = request.MinContractValue,
            MaxContractValue = request.MaxContractValue,
            WhatsAppNumber = request.WhatsAppNumber,
            Email = request.Email,
            AlertThreshold = request.AlertThreshold == 0 ? 65 : request.AlertThreshold
        };
        _db.SmmeProfiles.Add(profile);
        await _db.SaveChangesAsync();
        QueueBackfill(profile.Id);
        return CreatedAtAction(nameof(Get), new { id = profile.Id }, profile);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] ProfileRequest request)
    {
        var userId = User.GetUserId();
        var profile = await _db.SmmeProfiles.FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);
        if (profile is null) return NotFound();

        var capabilityChanged = profile.CapabilityStatement != request.CapabilityStatement
            || profile.Keywords != request.Keywords
            || profile.Provinces != request.Provinces;

        profile.CompanyName = request.CompanyName;
        profile.RegistrationNumber = request.RegistrationNumber;
        profile.CsdNumber = request.CsdNumber;
        profile.CidbGrading = request.CidbGrading;
        profile.BbbeeLevel = request.BbbeeLevel;
        profile.CapabilityStatement = request.CapabilityStatement;
        profile.Keywords = request.Keywords;
        profile.Provinces = request.Provinces;
        profile.MinContractValue = request.MinContractValue;
        profile.MaxContractValue = request.MaxContractValue;
        profile.WhatsAppNumber = request.WhatsAppNumber;
        profile.Email = request.Email;
        profile.AlertThreshold = request.AlertThreshold;

        // Stale matches from old profile — wipe so next sync regenerates for new capability
        if (capabilityChanged)
        {
            var oldMatches = _db.TenderMatches.Where(m => m.SmmeProfileId == id);
            _db.TenderMatches.RemoveRange(oldMatches);
        }

        await _db.SaveChangesAsync();

        // Matching inputs changed → old matches wiped above; rebuild against the open pool.
        if (capabilityChanged) QueueBackfill(profile.Id);

        return Ok(profile);
    }
}
