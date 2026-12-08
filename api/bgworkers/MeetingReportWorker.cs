using api.Infrastructure.Realtime;
using api.Managers.MeetingReports.Interfaces;

namespace api.BgWorkers;

/// <summary>
/// Referater og leverancer i baggrunden (step 16) med intervallet MeetingReports:WorkerIntervalSeconds (standard 15 sekunder): ved opstart
/// kommer arbejde, der var i gang, i kø igen. Hvert gennemløb opretter referater til stoppede møder og skriver Referat.md, og når ingen
/// tale-samtale, intet møde og intet svar i chatten er i gang (VoiceActivity.IsBusy, step 88), laves Transskribér igen, referater og leverancer
/// ét ad gangen via managers/MeetingReports/. Begynder en tale-samtale, et møde eller et svar midt i et stykke arbejde, stoppes kaldet til modellen, og arbejdet kommer
/// i kø igen, så transskriptionen af mødet går forud (step 15, Beslutninger).
/// </summary>
public class MeetingReportWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    VoiceActivity voiceActivity,
    ILogger<MeetingReportWorker> logger) : BackgroundService
{
    /// <summary>Så mange stykker arbejde laves højst pr. gennemløb, så oprydning og Referat.md ikke venter for længe.</summary>
    public const int BatchSize = 5;

    private static readonly TimeSpan VoiceCheckInterval = TimeSpan.FromMilliseconds(500);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, configuration.GetValue("MeetingReports:WorkerIntervalSeconds", 15)));
        try
        {
            await using (var scope = scopeFactory.CreateAsyncScope())
            {
                var recovered = await scope.ServiceProvider.GetRequiredService<IMeetingReportManager>().RecoverInterruptedAsync(stoppingToken);
                if (recovered > 0)
                {
                    logger.LogWarning("{Count} meeting reports, transcriptions or deliverables were interrupted by a restart and are queued again", recovered);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Worker} failed at startup", nameof(MeetingReportWorker));
        }

        using var timer = new PeriodicTimer(interval);
        try
        {
            do
            {
                try
                {
                    await using (var scope = scopeFactory.CreateAsyncScope())
                    {
                        await scope.ServiceProvider.GetRequiredService<IMeetingReportManager>().PrepareAsync(stoppingToken);
                    }

                    if (!voiceActivity.IsBusy)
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
                    logger.LogError(ex, "{Worker} failed", nameof(MeetingReportWorker));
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
                if (!await scope.ServiceProvider.GetRequiredService<IMeetingReportManager>().ProcessNextAsync(pause.Token))
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException) when (pause.IsCancellationRequested && !stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("{Worker} paused while the assistant is busy", nameof(MeetingReportWorker));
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
