using api.Infrastructure.AiAdapters;
using api.Managers.AiServers.Interfaces;

namespace api.BgWorkers;

/// <summary>
/// Kører modeloperationer (download, opdatering og sletning) i baggrunden: højst én ad gangen pr. server, flere servere samtidig
/// (aiservers.md regel 10). Annullering registreres i databasen af api og opdages ved hvert gennemløb.
/// </summary>
public class ModelOperationWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<ModelOperationWorker> logger) : BackgroundService
{
    // Kun ExecuteAsync rører ordbogen, så den kræver ingen lås.
    private readonly Dictionary<Guid, RunningOperation> _running = [];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, configuration.GetValue("AiServers:WorkerIntervalSeconds", 2)));
        await FailInterruptedAsync(stoppingToken);

        using var timer = new PeriodicTimer(interval);
        try
        {
            do
            {
                try
                {
                    await TickAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Forventet ved nedlukning.
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "{Worker} failed", nameof(ModelOperationWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
        finally
        {
            await StopRunningAsync();
        }
    }

    private async Task TickAsync(CancellationToken stoppingToken)
    {
        foreach (var (serverId, finished) in _running.Where(x => x.Value.Task.IsCompleted).ToList())
        {
            _running.Remove(serverId);
            finished.Cancellation.Dispose();
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<IAiServerManager>();

        var cancelIds = await manager.GetCancelRequestedOperationIdsAsync(stoppingToken);
        foreach (var running in _running.Values.Where(x => cancelIds.Contains(x.OperationId)))
        {
            await running.Cancellation.CancelAsync();
        }

        // Den ældste operation i kø pr. server, der ikke allerede kører noget.
        var queued = await manager.GetQueuedOperationsAsync(stoppingToken);
        foreach (var operation in queued.GroupBy(x => x.AiServerId).Select(x => x.First()))
        {
            if (_running.ContainsKey(operation.AiServerId))
            {
                continue;
            }

            var cancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            _running[operation.AiServerId] = new RunningOperation(operation.Id, cancellation, RunAsync(operation.Id, cancellation, stoppingToken));
        }
    }

    private async Task RunAsync(Guid operationId, CancellationTokenSource cancellation, CancellationToken stoppingToken)
    {
        await Task.Yield();
        await using var scope = scopeFactory.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<IAiServerManager>();
        try
        {
            await manager.RunOperationAsync(operationId, cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            await FinishAsync(manager, operationId, stoppingToken.IsCancellationRequested ? "api blev stoppet, mens operationen kørte. Start den igen." : null);
        }
        catch (Exception ex)
        {
            // Operationen kører uden en request, så fejlen gemmes på operationen, hvor administratoren ser den (bgworkers.md regel 5).
            // AI-serverens beskeder er skrevet til administratoren. Andre fejl er programfejl, som kun står i loggen.
            if (ex is AiServerException)
            {
                logger.LogWarning(ex, "Model operation {OperationId} failed", operationId);
            }
            else
            {
                logger.LogError(ex, "Model operation {OperationId} failed", operationId);
            }

            await FinishAsync(manager, operationId, ex is AiServerException ? ex.Message : "Uventet fejl. Se loggen.");
        }
    }

    /// <summary>Gemmer udfaldet uden stoppingToken, så det også når databasen ved nedlukning. error = null betyder annulleret.</summary>
    private async Task FinishAsync(IAiServerManager manager, Guid operationId, string? error)
    {
        try
        {
            if (error is null)
            {
                await manager.MarkOperationCancelledAsync(operationId, CancellationToken.None);
            }
            else
            {
                await manager.MarkOperationFailedAsync(operationId, error, CancellationToken.None);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not save the result of model operation {OperationId}", operationId);
        }
    }

    private async Task FailInterruptedAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var failed = await scope.ServiceProvider.GetRequiredService<IAiServerManager>().FailInterruptedOperationsAsync(stoppingToken);
            if (failed > 0)
            {
                logger.LogWarning("{Count} model operations were interrupted when api stopped and are marked as failed", failed);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "{Worker} could not mark interrupted operations", nameof(ModelOperationWorker));
        }
    }

    private async Task StopRunningAsync()
    {
        foreach (var running in _running.Values)
        {
            running.Cancellation.Cancel();
        }

        try
        {
            await Task.WhenAll(_running.Values.Select(x => x.Task)).WaitAsync(TimeSpan.FromSeconds(10));
        }
        catch (Exception ex) when (ex is TimeoutException or OperationCanceledException)
        {
            // Operationer, der ikke nåede at stoppe, markeres som fejlet ved næste opstart.
        }
    }

    private sealed record RunningOperation(Guid OperationId, CancellationTokenSource Cancellation, Task Task);
}
