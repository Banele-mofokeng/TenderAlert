using TenderAlert.Domain.Entities;

namespace TenderAlert.Application.Interfaces;

/// <summary>LLM-backed drafting of a bid response for a tender, tailored to an SMME profile.</summary>
public interface IBidDraftService
{
    /// <summary>Returns a markdown bid-response draft, or null if generation failed / budget exhausted.</summary>
    Task<string?> DraftAsync(Tender tender, SmmeProfile profile, CancellationToken ct = default);
}
