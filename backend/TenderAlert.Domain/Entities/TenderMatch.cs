namespace TenderAlert.Domain.Entities;

/// <summary>
/// The result of AI-scoring a tender against an SMME profile.
/// </summary>
public class TenderMatch
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TenderId { get; set; }
    public Tender Tender { get; set; } = null!;

    public Guid SmmeProfileId { get; set; }
    public SmmeProfile SmmeProfile { get; set; } = null!;

    /// <summary>0-100 relevance score from the LLM.</summary>
    public int Score { get; set; }

    /// <summary>One-line LLM explanation: "Matches your plumbing capability and Gauteng service area".</summary>
    public string? Reason { get; set; }

    public MatchStatus Status { get; set; } = MatchStatus.New;
    public bool AlertSent { get; set; }
    public DateTime? AlertSentUtc { get; set; }

    /// <summary>Set when a "closing soon" reminder has been sent, so we don't re-nudge.</summary>
    public DateTime? ReminderSentUtc { get; set; }

    /// <summary>AI-generated bid response draft (Pro perk). Null until requested.</summary>
    public string? BidDraft { get; set; }

    /// <summary>When the bid draft was last generated.</summary>
    public DateTime? BidDraftedUtc { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

public enum MatchStatus
{
    New = 0,
    Viewed = 1,
    Interested = 2,
    Dismissed = 3,
    Applied = 4
}
