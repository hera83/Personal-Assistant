using api.Managers.Workspace.Interfaces;

namespace api.BgWorkers;

/// <summary>
/// Rydder op i assistentens arbejdsmappe (step 52): sletter filer, der ikke er rettet i Workspace:RetentionHours timer (standard 72, 0 = aldrig).
/// Rent vedligeholdelsesjob med fast interval (bgworkers.md regel 7). Sletter via WorkspaceManager.
/// </summary>
public class WorkspaceCleanupWorker(IServiceScopeFactory scopeFactory, ILogger<WorkspaceCleanupWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            do
            {
                try
                {
                    await RunOnceAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Forventet ved nedlukning.
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "{Worker} failed", nameof(WorkspaceCleanupWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }

    /// <summary>Ét gennemløb. Til testene, så de ikke skal vente på timeren.</summary>
    public async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<IWorkspaceManager>();
        await manager.PurgeExpiredAsync(cancellationToken);
    }
}
