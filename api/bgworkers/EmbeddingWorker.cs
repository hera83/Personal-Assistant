using api.Infrastructure.AiAdapters;
using api.Infrastructure.Connections;
using api.Infrastructure.Realtime;
using api.Managers.Embeddings;
using api.Managers.Embeddings.Interfaces;

namespace api.BgWorkers;

/// <summary>
/// Embeddings i baggrunden (step 25) med intervallet Embeddings:WorkerIntervalSeconds (standard 30 sekunder) via managers/Embeddings/: tekster
/// uden en embedding fra rollen Embeddings' model får en, op til EmbeddingManager.MaxPerRound pr. gennemløb, og flere gennemløb i træk, når der
/// er flere. Kører med lav prioritet: intet, mens en tale-samtale, et møde eller et svar i chatten er i gang (VoiceActivity.IsBusy, step 88), og begynder
/// en, mens jobbet arbejder,
/// stoppes kaldet til modellen, og teksterne beregnes senere. Efter en fejl (fx en server, der ikke svarer) venter jobbet RetryAfterFailure.
/// Gen-indekseringen efter et skift af model stoppes ved at fjerne modellen fra rollen.
/// </summary>
public class EmbeddingWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    VoiceActivity voiceActivity,
    ILogger<EmbeddingWorker> logger) : BackgroundService
{
    private static readonly TimeSpan RetryAfterFailure = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan VoiceCheckInterval = TimeSpan.FromMilliseconds(500);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, configuration.GetValue("Embeddings:WorkerIntervalSeconds", 30)));
        using var timer = new PeriodicTimer(interval);
        var pausedUntil = DateTime.MinValue;
        try
        {
            do
            {
                if (DateTime.UtcNow < pausedUntil || voiceActivity.IsBusy)
                {
                    continue;
                }

                try
                {
                    await RunOnceAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Forventet ved nedlukning.
                }
                catch (Exception ex) when (ex is AiServerException or ConnectionSecretException)
                {
                    // En server, der ikke svarer, eller en nøgle, der ikke kan læses: en advarsel, og et nyt forsøg om lidt.
                    logger.LogWarning(ex, "{Worker} failed and waits {Minutes} minutes", nameof(EmbeddingWorker), RetryAfterFailure.TotalMinutes);
                    pausedUntil = DateTime.UtcNow + RetryAfterFailure;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "{Worker} failed", nameof(EmbeddingWorker));
                    pausedUntil = DateTime.UtcNow + RetryAfterFailure;
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }

    /// <summary>Gennemløb, til alt er beregnet, eller en tale-samtale, et møde eller et svar i chatten begynder. Returnerer antallet, der blev gemt (testene kalder den).</summary>
    public async Task<int> RunOnceAsync(CancellationToken stoppingToken)
    {
        using var pause = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        var watcher = WatchVoiceAsync(pause);
        var total = 0;
        try
        {
            int saved;
            do
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                saved = await scope.ServiceProvider.GetRequiredService<IEmbeddingManager>().ProcessPendingAsync(pause.Token);
                total += saved;
            } while (saved == EmbeddingManager.MaxPerRound && !pause.IsCancellationRequested);
        }
        catch (OperationCanceledException) when (pause.IsCancellationRequested && !stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("{Worker} paused while the assistant is busy", nameof(EmbeddingWorker));
        }
        finally
        {
            await pause.CancelAsync();
            try
            {
                await watcher;
            }
            catch (OperationCanceledException)
            {
                // Vagten stoppes altid sammen med gennemløbet.
            }
        }

        return total;
    }

    /// <summary>Stopper gennemløbet, så snart en tale-samtale, et møde eller et svar i chatten begynder.</summary>
    private async Task WatchVoiceAsync(CancellationTokenSource pause)
    {
        while (!pause.IsCancellationRequested)
        {
            if (voiceActivity.IsBusy)
            {
                await pause.CancelAsync();
                return;
            }

            await Task.Delay(VoiceCheckInterval, pause.Token);
        }
    }
}
