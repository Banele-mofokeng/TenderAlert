namespace TenderAlert.Domain.Entities;

/// <summary>Audit log of every WhatsApp alert sent - also enforces Free tier monthly caps.</summary>
public class AlertLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SmmeProfileId { get; set; }
    public Guid TenderMatchId { get; set; }
    public string Channel { get; set; } = "whatsapp";
    public bool Delivered { get; set; }
    public string? Error { get; set; }
    public DateTime SentUtc { get; set; } = DateTime.UtcNow;
}
