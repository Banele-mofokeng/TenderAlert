using System.Security.Claims;
using TenderAlert.Domain.Entities;

namespace TenderAlert.API.Auth;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Current authenticated user id from the JWT. Throws if absent/invalid.</summary>
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id)
            ? id
            : throw new UnauthorizedAccessException("Missing or invalid user id claim.");
    }

    public static bool IsAdmin(this ClaimsPrincipal principal)
        => principal.IsInRole(nameof(UserRole.Admin));
}
