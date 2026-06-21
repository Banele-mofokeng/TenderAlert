namespace TenderAlert.Application.Interfaces;

/// <summary>
/// Caps how many LLM scoring calls may run per UTC day, to stop runaway API spend.
/// </summary>
public interface ILlmBudget
{
    /// <summary>Reserve one call. Returns false if the daily cap is already reached.</summary>
    bool TryConsume();

    /// <summary>Calls remaining in the current UTC day.</summary>
    int Remaining { get; }
}
