using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TenderAlert.Application.Services;

namespace TenderAlert.Infrastructure.Background;

/// <summary>
/// Runs the sync + matching pipeline on a fixed interval (default 30 min).
/// Scoped services are resolved per-run via IServiceScopeFactory.
/// </summary>
public class TenderSyncBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TenderSyncBackgroundService> _logger;
    private readonly TimeSpan _interval;

    public TenderSyncBackgroundService(
        IServiceScopeFactory scopeFactory,
        IConfiguration config,
        ILogger<TenderSyncBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _interval = TimeSpan.FromMinutes(config.GetValue("Sync:IntervalMinutes", 30));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Small startup delay so the API boots cleanly first.
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();

                    var sync = scope.ServiceProvider.GetRequiredService<TenderSyncOrchestrator>();
                    var run = await sync.RunAsync(stoppingToken);
                    _logger.LogInformation("Sync complete: {Fetched} releases, {Upserted} tenders", run.ReleasesFetched, run.TendersUpserted);

                    var matching = scope.ServiceProvider.GetRequiredService<MatchingOrchestrator>();
                    await matching.MatchNewTendersAsync(stoppingToken);
                    await matching.SendClosingRemindersAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break; // graceful shutdown — exit the loop quietly
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Sync cycle failed - will retry next interval");
                }

                await Task.Delay(_interval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected on host shutdown (startup delay or inter-cycle delay cancelled). Swallow.
        }
    }
}
