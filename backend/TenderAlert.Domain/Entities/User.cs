namespace TenderAlert.Domain.Entities;

/// <summary>
/// An authenticated account. Owns one or more <see cref="SmmeProfile"/>s.
/// </summary>
public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Email { get; set; } = string.Empty;

    /// <summary>BCrypt hash — never store plaintext.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.User;

    /// <summary>Paid plan. Lapses to Free once <see cref="SubscriptionExpiresUtc"/> passes.</summary>
    public SubscriptionTier Tier { get; set; } = SubscriptionTier.Free;

    /// <summary>When the current paid plan ends. Null for Free.</summary>
    public DateTime? SubscriptionExpiresUtc { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public ICollection<SmmeProfile> Profiles { get; set; } = new List<SmmeProfile>();

    /// <summary>Tier actually in force right now — Free if the paid plan has lapsed.</summary>
    public SubscriptionTier EffectiveTier =>
        Tier != SubscriptionTier.Free && (SubscriptionExpiresUtc == null || SubscriptionExpiresUtc < DateTime.UtcNow)
            ? SubscriptionTier.Free
            : Tier;
}

public enum UserRole
{
    User = 0,
    Admin = 1
}

public enum SubscriptionTier
{
    Free = 0,       // 5 alerts/month
    Starter = 1,    // R499  - unlimited alerts + matching
    Pro = 2,        // R1499 - + AI bid drafting
    Enterprise = 3  // R2999 - + compliance pack assembly
}
