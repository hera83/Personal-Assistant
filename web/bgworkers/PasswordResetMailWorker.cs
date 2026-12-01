using web.Infrastructure.Authentication;
using web.Managers.Users.Interfaces;

namespace web.BgWorkers;

/// <summary>
/// Sender mailene til Glemt adgangskode? (step 20) fra PasswordResetQueue via managers/Users/. Hver anmodning har sit eget scope (bgworkers.md regel 4).
/// Jobbet venter på køen i stedet for et interval. E-mailen logges aldrig (logging.md regel 5).
/// </summary>
public class PasswordResetMailWorker(PasswordResetQueue queue, IServiceScopeFactory scopeFactory, ILogger<PasswordResetMailWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var email in queue.ReadAllAsync(stoppingToken))
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<IUserManager>().SendPasswordResetAsync(email, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "{Worker} failed", nameof(PasswordResetMailWorker));
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Forventet ved nedlukning.
        }
    }
}
