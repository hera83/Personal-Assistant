using api.Infrastructure.Realtime;
using api.Managers.Memories.Interfaces;

namespace api.BgWorkers;

/// <summary>
/// Hukommelsen i baggrunden (step 13) med intervallet Memory:WorkerIntervalSeconds (standard 60 sekunder): sletter midlertidige samtaler
/// efter Conversations:TemporaryRetentionHours og laver resuméer og forslag til hukommelse for op til BatchSize samtaler, der har stået
/// stille (managers/Memories/). Kører med lav prioritet: intet, mens en tale-samtale, et møde eller et svar i chatten er i gang (VoiceActivity.IsBusy,
/// step 88), og begynder en, mens jobbet arbejder, stoppes kaldet til modellen, og samtalen behandles igen senere. Efter en fejl (fx en server, der ikke svarer) venter
/// jobbet RetryAfterFailure, før det prøver igen, så loggen ikke fyldes.
/// </summary>
public class MemoryWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    VoiceActivity voiceActivity,
    ILogger<MemoryWorker> logger) : BackgroundService
{
    /// <summary>Så mange samtaler behandles højst pr. gennemløb.</summary>
    public const int BatchSize = 3;

    private static readonly TimeSpan RetryAfterFailure = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan VoiceCheckInterval = TimeSpan.FromMilliseconds(500);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, configuration.GetValue("Memory:WorkerIntervalSeconds", 60)));
        using var timer = new PeriodicTimer(interval);
        var pausedUntil = DateTime.MinValue;
        try
        {
            do
            {
                try
                {
                    await using (var scope = scopeFactory.CreateAsyncScope())
                    {
                        await scope.ServiceProvider.GetRequiredService<IMemoryManager>().DeleteExpiredTemporaryAsync(stoppingToken);
                    }

                    if (DateTime.UtcNow >= pausedUntil && !voiceActivity.IsBusy)
                    {
                        await ProcessBatchAsync(stoppingToken);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Forventet ved nedlukning.
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "{Worker} failed", nameof(MemoryWorker));
                    pausedUntil = DateTime.UtcNow + RetryAfterFailure;
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }

    private async Task ProcessBatchAsync(CancellationToken stoppingToken)
    {
        using var pause = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        var watcher = WatchVoiceAsync(pause);
        try
        {
            for (var i = 0; i < BatchSize && !pause.IsCancellationRequested; i++)
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var memory = scope.ServiceProvider.GetRequiredService<IMemoryManager>();

                // Samtalerne først, derefter møderne med et færdigt referat (step 16).
                if (!await memory.ProcessNextAsync(pause.Token) && !await memory.ProcessNextMeetingAsync(pause.Token))
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException) when (pause.IsCancellationRequested && !stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("{Worker} paused while the assistant is busy", nameof(MemoryWorker));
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
