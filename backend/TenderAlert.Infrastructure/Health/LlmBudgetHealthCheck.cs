using Microsoft.Extensions.Diagnostics.HealthChecks;
using TenderAlert.Application.Interfaces;

namespace TenderAlert.Infrastructure.Health;

/// <summary>Degraded when the daily LLM call budget is exhausted (matching paused for the day).</summary>
public class LlmBudgetHealthCheck : IHealthCheck
{
    private readonly ILlmBudget _budget;
    public LlmBudgetHealthCheck(ILlmBudget budget) => _budget = budget;

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        var remaining = _budget.Remaining;
        var data = new Dictionary<string, object> { ["remaining"] = remaining };

        var result = remaining > 0
            ? HealthCheckResult.Healthy($"{remaining} LLM calls left today.", data)
            : HealthCheckResult.Degraded("Daily LLM budget exhausted — matching paused until UTC midnight.", data: data);
        return Task.FromResult(result);
    }
}
