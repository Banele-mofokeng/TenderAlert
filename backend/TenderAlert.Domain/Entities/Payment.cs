namespace TenderAlert.Domain.Entities;

/// <summary>Record of a Paystack transaction — also the idempotency key for applying upgrades.</summary>
public class Payment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    /// <summary>Paystack transaction reference. Unique.</summary>
    public string Reference { get; set; } = string.Empty;

    public SubscriptionTier Tier { get; set; }
    public long AmountCents { get; set; }

    /// <summary>"success", "failed", etc. (Paystack status).</summary>
    public string Status { get; set; } = string.Empty;

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
