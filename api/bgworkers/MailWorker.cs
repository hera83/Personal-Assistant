using api.Managers.Mail.Interfaces;

namespace api.BgWorkers;

/// <summary>
/// Overvåger assistentens postkasse (step 20) via managers/Mail/ i runder med Mail:WorkerIntervalSeconds (standard 120). Hver runde har sit eget
/// scope (bgworkers.md regel 4): den henter nye mails og venter med IDLE i resten af runden, så nye mails kommer med det samme, og næste runde
/// starter lige efter. Uden IDLE hentes nye mails én gang pr. runde.
/// </summary>
public class MailWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<MailWorker> logger) : BackgroundService
{
    /// <summary>Runden slutter så længe før næste, så der er tid til at logge ud og forbinde igen.</summary>
    private static readonly TimeSpan RoundMargin = TimeSpan.FromSeconds(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(15, configuration.GetValue("Mail:WorkerIntervalSeconds", 120)));
        var idle = interval - RoundMargin;
        using var timer = new PeriodicTimer(interval);
        try
        {
            do
            {
                await RunOnceAsync(idle, stoppingToken);
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }

    /// <summary>Én runde. Testene kalder den med idle 0 eller et par sekunder.</summary>
    public async Task RunOnceAsync(TimeSpan idle, CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var manager = scope.ServiceProvider.GetRequiredService<IMailManager>();
            await manager.MonitorAsync(idle, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Forventet ved nedlukning.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Worker} failed", nameof(MailWorker));
        }
    }
}
