namespace TenderAlert.Domain.Entities;

/// <summary>
/// A tender pulled from the National Treasury eTenders OCDS API.
/// Upserted by Ocid - the same tender can receive updated releases over time.
/// </summary>
public class Tender
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>OCDS contracting process id e.g. "ocds-9t57fa-123456". Unique key for upserts.</summary>
    public string Ocid { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Category { get; set; }
    public string? MainProcurementCategory { get; set; }
    public string? Province { get; set; }
    public string? DeliveryLocation { get; set; }
    public string? EligibilityCriteria { get; set; }
    public string? SpecialConditions { get; set; }
    public string? ProcuringEntityName { get; set; }
    public string? BuyerName { get; set; }
    public string? Status { get; set; }

    public decimal? EstimatedValue { get; set; }
    public string? Currency { get; set; }

    public DateTime? TenderPeriodStart { get; set; }
    public DateTime? TenderPeriodEnd { get; set; } // closing date - drives deadline alerts

    public bool HasBriefingSession { get; set; }
    public bool BriefingCompulsory { get; set; }
    public DateTime? BriefingDate { get; set; }
    public string? BriefingVenue { get; set; }

    public string? ContactName { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }

    /// <summary>Serialized JSON list of document urls from the OCDS documents[] array.</summary>
    public string? DocumentsJson { get; set; }

    public DateTime FirstSeenUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastUpdatedUtc { get; set; } = DateTime.UtcNow;

    public ICollection<TenderMatch> Matches { get; set; } = new List<TenderMatch>();
}
