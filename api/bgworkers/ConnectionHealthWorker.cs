using api.Managers.Connections.Interfaces;

namespace api.BgWorkers;

/// <summary>Statusjobbet: tjekker alle aktive forbindelser med et fast interval og gemmer status (connections.md regel 10).</summary>
public class ConnectionHealthWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<ConnectionHealthWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(10, configuration.GetValue("Connections:WorkerIntervalSeconds", 120)));
        using var timer = new PeriodicTimer(interval);
        try
        {
            do
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var manager = scope.ServiceProvider.GetRequiredService<IConnectionsManager>();
                    await manager.CheckAllAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Forventet ved nedlukning.
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "{Worker} failed", nameof(ConnectionHealthWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }
}
