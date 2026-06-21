using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TenderAlert.API.Auth;
using TenderAlert.Application.Billing;
using TenderAlert.Application.Interfaces;
using TenderAlert.Application.Services;
using TenderAlert.Domain.Entities;

namespace TenderAlert.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class BillingController : ControllerBase
{
    private readonly IAppDbContext _db;
    private readonly BillingService _billing;
    private readonly IConfiguration _config;

    public BillingController(IAppDbContext db, BillingService billing, IConfiguration config)
    {
        _db = db;
        _billing = billing;
        _config = config;
    }

    /// <summary>Available paid plans and prices.</summary>
    [HttpGet("plans")]
    public IActionResult Plans() => Ok(TierPlan.Catalogue());

    /// <summary>Current subscription state for the signed-in account.</summary>
    [HttpGet("subscription")]
    public async Task<IActionResult> Subscription()
    {
        var userId = User.GetUserId();
        var user = await _db.Users
            .Where(u => u.Id == userId)
            .Select(u => new { tier = u.EffectiveTier.ToString(), plan = u.Tier.ToString(), u.SubscriptionExpiresUtc })
            .FirstOrDefaultAsync();
        return user is null ? NotFound() : Ok(user);
    }

    public record CheckoutRequest(SubscriptionTier Tier);

    /// <summary>Start a Paystack checkout; returns the URL to redirect the user to.</summary>
    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout([FromBody] CheckoutRequest request, CancellationToken ct)
    {
        var result = await _billing.CheckoutAsync(User.GetUserId(), request.Tier, _config["Paystack:CallbackUrl"], ct);
        if (!result.Success) return BadRequest(result.Error ?? "Checkout failed.");
        return Ok(new { authorizationUrl = result.AuthorizationUrl, reference = result.Reference });
    }

    /// <summary>Verify a payment after redirect back (fallback to the webhook).</summary>
    [HttpGet("verify")]
    public async Task<IActionResult> Verify([FromQuery] string reference, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(reference)) return BadRequest("reference required.");
        var applied = await _billing.VerifyAndApplyAsync(reference, ct);
        return Ok(new { applied });
    }
}
