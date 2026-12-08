using api.Infrastructure.Realtime;
using api.Managers.Projects.Interfaces;

namespace api.BgWorkers;

/// <summary>
/// Projektbeskrivelsen bygges op efter samtalen (step 70) med intervallet Projects:BriefWorkerIntervalSeconds (standard 60 sekunder): op til
/// BatchSize samtaler i projekter, der har stået stille i Projects:BriefIdleMinutes, læses af rollen Hukommelse, og det nye lægges i
/// projektbeskrivelsen (managers/Projects/). Kører med lav prioritet: intet, mens en tale-samtale, et møde eller et svar i chatten er i gang
/// (VoiceActivity.IsBusy, step 88), og begynder en, mens jobbet arbejder, stoppes kaldet til modellen, og samtalen behandles igen senere. Efter en fejl (fx en server, der ikke
/// svarer) venter jobbet RetryAfterFailure, før det prøver igen, så loggen ikke fyldes.
/// </summary>
public class ProjectBriefWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    VoiceActivity voiceActivity,
    ILogger<ProjectBriefWorker> logger) : BackgroundService
{
    /// <summary>Så mange samtaler behandles højst pr. gennemløb.</summary>
    public const int BatchSize = 3;

    private static readonly TimeSpan RetryAfterFailure = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan VoiceCheckInterval = TimeSpan.FromMilliseconds(500);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, configuration.GetValue("Projects:BriefWorkerIntervalSeconds", 60)));
        using var timer = new PeriodicTimer(interval);
        var pausedUntil = DateTime.MinValue;
        try
        {
            do
            {
                try
                {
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
                    logger.LogError(ex, "{Worker} failed", nameof(ProjectBriefWorker));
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
                if (!await scope.ServiceProvider.GetRequiredService<IProjectManager>().ProcessNextBriefAsync(pause.Token))
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException) when (pause.IsCancellationRequested && !stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("{Worker} paused while the assistant is busy", nameof(ProjectBriefWorker));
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
