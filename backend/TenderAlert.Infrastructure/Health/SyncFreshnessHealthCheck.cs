using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.DependencyInjection;
using TenderAlert.Application.Interfaces;

namespace TenderAlert.Infrastructure.Health;

/// <summary>
/// Reports unhealthy if the background sync hasn't succeeded within a few intervals —
/// catches a silently stalled pipeline (the kind of failure that loses revenue quietly).
/// </summary>
public class SyncFreshnessHealthCheck : IHealthCheck
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly int _intervalMinutes;

    public SyncFreshnessHealthCheck(IServiceScopeFactory scopeFactory, IConfiguration config)
    {
        _scopeFactory = scopeFactory;
        _intervalMinutes = config.GetValue("Sync:IntervalMinutes", 30);
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();

        var lastSuccess = await db.SyncRuns
            .Where(r => r.Success)
            .OrderByDescending(r => r.CompletedUtc)
            .Select(r => r.CompletedUtc)
            .FirstOrDefaultAsync(ct);

        if (lastSuccess is null || lastSuccess == default(DateTime))
            return HealthCheckResult.Degraded("No successful sync yet.");

        var age = DateTime.UtcNow - lastSuccess.Value;
        var data = new Dictionary<string, object>
        {
            ["lastSuccessUtc"] = lastSuccess.Value,
            ["ageMinutes"] = Math.Round(age.TotalMinutes, 1),
        };

        // Allow ~3 missed cycles before flagging unhealthy.
        var staleThreshold = TimeSpan.FromMinutes(_intervalMinutes * 3 + 5);
        if (age > staleThreshold)
            return HealthCheckResult.Unhealthy($"Last successful sync was {age.TotalMinutes:F0} min ago.", data: data);

        return HealthCheckResult.Healthy("Sync is current.", data);
    }
}
