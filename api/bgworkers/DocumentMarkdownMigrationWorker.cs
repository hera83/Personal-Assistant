using api.Managers.Documents.Interfaces;

namespace api.BgWorkers;

/// <summary>
/// Laver de filer i dokumenterne, der ikke er Markdown, om til Markdown (step 54) via managers/Documents/ (MigrateToMarkdownAsync): ved
/// opstart og derefter med intervallet Documents:MigrationIntervalMinutes (standard 60, 0 slår jobbet fra). Et gennemløb tager filerne
/// i portioner på <see cref="BatchSize"/>, til der ikke er flere. Originalen bliver en version, og en fil, der ikke kan laves om, får
/// fejlen gemt og prøves ikke igen, så jobbet er idempotent og kan genoptages efter en genstart.
/// </summary>
public class DocumentMarkdownMigrationWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<DocumentMarkdownMigrationWorker> logger) : BackgroundService
{
    public const int BatchSize = 20;

    /// <summary>Så mange portioner højst i ét gennemløb, så jobbet aldrig kører i ring.</summary>
    private const int MaxBatchesPerRun = 500;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var minutes = configuration.GetValue("Documents:MigrationIntervalMinutes", 60);
        if (minutes <= 0)
        {
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(minutes));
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
                    logger.LogError(ex, "{Worker} failed", nameof(DocumentMarkdownMigrationWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }

    /// <summary>Ét gennemløb: portioner i træk, til der ikke er flere filer at lave om. Ét scope pr. portion. Giver antallet, der er lavet om.</summary>
    public async Task<int> RunOnceAsync(CancellationToken cancellationToken = default)
    {
        var converted = 0;
        var failed = 0;
        for (var batch = 0; batch < MaxBatchesPerRun; batch++)
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var manager = scope.ServiceProvider.GetRequiredService<IDocumentManager>();
            var result = await manager.MigrateToMarkdownAsync(BatchSize, cancellationToken);
            converted += result.Converted;
            failed += result.Failed;

            // En portion uden fremskridt (fx filer, der er ændret imens) stopper gennemløbet, så det næste tager dem.
            if (result.Found < BatchSize || result.Converted + result.Failed == 0)
            {
                break;
            }
        }

        if (converted + failed > 0)
        {
            logger.LogInformation("{Worker}: {Converted} document files converted to Markdown, {Failed} could not be converted",
                nameof(DocumentMarkdownMigrationWorker), converted, failed);
        }

        return converted;
    }
}
