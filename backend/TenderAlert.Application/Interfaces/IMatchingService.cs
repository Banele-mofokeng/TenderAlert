using TenderAlert.Domain.Entities;

namespace TenderAlert.Application.Interfaces;

public record MatchResult(int Score, string Reason);

/// <summary>LLM-backed scoring of a tender against an SMME profile.</summary>
public interface IMatchingService
{
    Task<MatchResult> ScoreAsync(Tender tender, SmmeProfile profile, CancellationToken ct = default);
}
