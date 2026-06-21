using Microsoft.Extensions.Configuration;
using TenderAlert.Application.Interfaces;

namespace TenderAlert.Infrastructure.External;

/// <summary>
/// Process-local daily LLM call budget. Thread-safe, resets on UTC date rollover.
/// Note: per-process only — resets on restart and is not shared across instances.
/// For multi-instance prod, back this with a distributed counter (e.g. Redis).
/// </summary>
public class InMemoryLlmBudget : ILlmBudget
{
    private readonly int _maxPerDay;
    private readonly object _gate = new();
    private DateOnly _day = DateOnly.FromDateTime(DateTime.UtcNow);
    private int _used;

    public InMemoryLlmBudget(IConfiguration config)
    {
        _maxPerDay = config.GetValue("Anthropic:MaxCallsPerDay", 5000);
    }

    public bool TryConsume()
    {
        lock (_gate)
        {
            RollIfNewDay();
            if (_used >= _maxPerDay) return false;
            _used++;
            return true;
        }
    }

    public int Remaining
    {
        get
        {
            lock (_gate)
            {
                RollIfNewDay();
                return Math.Max(0, _maxPerDay - _used);
            }
        }
    }

    private void RollIfNewDay()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (today != _day)
        {
            _day = today;
            _used = 0;
        }
    }
}
