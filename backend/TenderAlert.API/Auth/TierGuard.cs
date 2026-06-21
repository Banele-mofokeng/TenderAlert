using Microsoft.EntityFrameworkCore;
using TenderAlert.Application.Interfaces;
using TenderAlert.Domain.Entities;

namespace TenderAlert.API.Auth;

/// <summary>
/// Plan gating for paid features. Reads the user's <see cref="User.EffectiveTier"/> live from
/// the database — never the JWT — because a subscription can be bought or lapse mid-token.
/// </summary>
public static class TierGuard
{
    public static async Task<bool> HasTierAsync(
        IAppDbContext db, Guid userId, SubscriptionTier required, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        return user is not null && (int)user.EffectiveTier >= (int)required;
    }
}
