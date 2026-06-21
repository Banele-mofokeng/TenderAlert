namespace TenderAlert.Domain.Entities;

/// <summary>Tracks each eTenders API sync so we only pull deltas (dateFrom = last successful run).</summary>
public class SyncRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime StartedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedUtc { get; set; }
    public int ReleasesFetched { get; set; }
    public int TendersUpserted { get; set; }
    public bool Success { get; set; }
    public string? Error { get; set; }
}
