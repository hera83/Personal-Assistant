using api.Managers.Documents.Interfaces;

namespace api.BgWorkers;

/// <summary>
/// Tømmer papirkurven i dokumenterne for det, der har ligget der længere end Documents:TrashRetentionDays (standard 30, 0 = aldrig).
/// Rent vedligeholdelsesjob med fast interval (bgworkers.md regel 7). Mapper og filer slettes via DocumentManager, fordi både
/// mapper og filer skal med (hybrid-reglen i managers.md).
/// </summary>
public class DocumentTrashWorker(IServiceScopeFactory scopeFactory, ILogger<DocumentTrashWorker> logger) : BackgroundService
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
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var manager = scope.ServiceProvider.GetRequiredService<IDocumentManager>();
                    await manager.PurgeExpiredTrashAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Forventet ved nedlukning.
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "{Worker} failed", nameof(DocumentTrashWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }
}
