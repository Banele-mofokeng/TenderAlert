namespace TenderAlert.Domain.Entities;

/// <summary>
/// The company profile used for AI matching. One per subscriber business.
/// </summary>
public class SmmeProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Owning account. All reads/writes are scoped to this user.</summary>
    public Guid UserId { get; set; }
    public User? User { get; set; }

    public string CompanyName { get; set; } = string.Empty;
    public string? RegistrationNumber { get; set; }      // CIPC reg no
    public string? CsdNumber { get; set; }               // Central Supplier Database (MAAA...)
    public string? CidbGrading { get; set; }             // e.g. "3CE" for construction
    public string? BbbeeLevel { get; set; }              // e.g. "Level 1"

    /// <summary>Freetext description of what the company does. Primary AI matching input.</summary>
    public string CapabilityStatement { get; set; } = string.Empty;

    /// <summary>Comma separated industry keywords e.g. "construction,plumbing,civil works".</summary>
    public string Keywords { get; set; } = string.Empty;

    /// <summary>Comma separated provinces the company can service e.g. "Gauteng,Free State".</summary>
    public string Provinces { get; set; } = string.Empty;

    public decimal? MinContractValue { get; set; }
    public decimal? MaxContractValue { get; set; }

    public string WhatsAppNumber { get; set; } = string.Empty; // E.164 e.g. 27821234567
    public string? Email { get; set; }

    public bool AlertsEnabled { get; set; } = true;

    /// <summary>Minimum AI match score (0-100) before an alert is sent.</summary>
    public int AlertThreshold { get; set; } = 65;

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public ICollection<TenderMatch> Matches { get; set; } = new List<TenderMatch>();
}
