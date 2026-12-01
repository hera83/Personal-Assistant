using api.Managers.Knowledge;
using api.Managers.Knowledge.Interfaces;

namespace api.BgWorkers;

/// <summary>
/// Deler nye og rettede dokumenter op i afsnit til søgning og RAG (managers/Knowledge/) med intervallet Knowledge:WorkerIntervalSeconds
/// (standard 10 sekunder). Er der flere filer, end der kan nås i ét gennemløb, fortsætter den med det samme.
/// </summary>
public class DocumentIndexingWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<DocumentIndexingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, configuration.GetValue("Knowledge:WorkerIntervalSeconds", 10)));
        using var timer = new PeriodicTimer(interval);
        try
        {
            do
            {
                try
                {
                    int processed;
                    do
                    {
                        await using var scope = scopeFactory.CreateAsyncScope();
                        var manager = scope.ServiceProvider.GetRequiredService<IKnowledgeManager>();
                        processed = await manager.IndexPendingAsync(stoppingToken);
                    } while (processed == KnowledgeManager.BatchSize && !stoppingToken.IsCancellationRequested);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Forventet ved nedlukning.
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "{Worker} failed", nameof(DocumentIndexingWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }
}
