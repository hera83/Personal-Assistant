using api.Managers.Meetings.Interfaces;

namespace api.BgWorkers;

/// <summary>
/// Mødeoptagelserne (step 15): ved opstart afsluttes optagelser, der kørte, da api blev stoppet, med det, der nåede at blive gemt, så
/// lyden og transskriptionen får deres filer i mødets mappe. Derefter stoppes optagelser, hvor forbindelsen ikke er kommet tilbage inden
/// for Meetings:ReconnectMinutes, så en glemt fane ikke holder en optagelse åben for altid, og længden af optagelserne i gang gemmes,
/// så den er kendt efter en genstart.
/// </summary>
public class MeetingRecordingWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    TimeProvider time,
    ILogger<MeetingRecordingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Clamp(configuration.GetValue("Meetings:WorkerIntervalSeconds", 60), 1, 3600));
        var reconnect = TimeSpan.FromMinutes(Math.Clamp(configuration.GetValue("Meetings:ReconnectMinutes", 30), 1, 24 * 60));
        var recovered = false;
        using var timer = new PeriodicTimer(interval);
        try
        {
            do
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var manager = scope.ServiceProvider.GetRequiredService<IMeetingManager>();
                    if (!recovered)
                    {
                        await manager.RecoverInterruptedAsync(stoppingToken);
                        recovered = true;
                    }

                    await manager.StopIdleRecordingsAsync(time.GetUtcNow().UtcDateTime - reconnect, stoppingToken);
                    await manager.SaveLiveDurationsAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Forventet ved nedlukning.
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "{Worker} failed", nameof(MeetingRecordingWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }
}
