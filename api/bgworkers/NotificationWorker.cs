using api.Dtos.Realtime;
using api.Infrastructure.Realtime;
using api.Managers.Notifications.Dtos;
using api.Managers.Notifications.Interfaces;

namespace api.BgWorkers;

/// <summary>
/// Notifikationer og påmindelser (step 19): hvert Notifications:WorkerIntervalSeconds (standard 15) kommer påmindelserne, frister i morgen
/// giver notifikationer, og nye notifikationer leveres med push og på brugerens åbne forbindelser (notification). Én gang i timen slettes
/// gamle notifikationer og færdige påmindelser.
/// </summary>
public class NotificationWorker(
    IServiceScopeFactory scopeFactory,
    RealtimeConnections connections,
    IConfiguration configuration,
    TimeProvider time,
    ILogger<NotificationWorker> logger) : BackgroundService
{
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromHours(1);
    private DateTimeOffset _nextCleanup = DateTimeOffset.MinValue;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, configuration.GetValue("Notifications:WorkerIntervalSeconds", 15)));
        using var timer = new PeriodicTimer(interval);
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
                    logger.LogError(ex, "{Worker} failed", nameof(NotificationWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }

    /// <summary>Ét gennemløb. Testene kalder det direkte.</summary>
    public async Task<NotificationRunDto> RunOnceAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<INotificationManager>();
        var run = await manager.ProcessAsync(stoppingToken);
        foreach (var notification in run.Delivered)
        {
            var userId = notification.UserId!.Value;
            await connections.SendToUserAsync(userId, notification.ToNotificationMessageDto(run.UnreadCounts.GetValueOrDefault(userId)), stoppingToken);
        }

        if (time.GetUtcNow() >= _nextCleanup)
        {
            await manager.CleanupAsync(stoppingToken);
            _nextCleanup = time.GetUtcNow() + CleanupInterval;
        }

        return run;
    }
}
