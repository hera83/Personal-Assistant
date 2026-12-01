using api.Dtos.Realtime;
using api.Infrastructure.Realtime;
using api.Managers.MeetingReports.Interfaces;

namespace api.BgWorkers;

/// <summary>
/// Forslag til beslutninger og opgaver under møder (step 17): hvert LiveDecisions:WorkerIntervalSeconds ser jobbet efter møder, der optager og
/// er klar (brugerens interval er gået, og der er sagt noget nyt), og sender nye forslag til brugerens åbne forbindelser (meeting_suggestions).
/// Lav prioritet: intet udtræk, mens assistenten svarer på sit navn i et møde, og et udtræk, der kører, stoppes, når et svar begynder, og
/// prøves igen ved næste gennemløb.
/// </summary>
public class LiveSuggestionWorker(
    IServiceScopeFactory scopeFactory,
    VoiceActivity voiceActivity,
    RealtimeConnections connections,
    IConfiguration configuration,
    ILogger<LiveSuggestionWorker> logger) : BackgroundService
{
    /// <summary>Højst så mange møder pr. gennemløb, så et enkelt gennemløb ikke holder modellen længe.</summary>
    private const int MaxMeetingsPerRun = 3;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, configuration.GetValue("LiveDecisions:WorkerIntervalSeconds", 15)));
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
                    logger.LogError(ex, "{Worker} failed", nameof(LiveSuggestionWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }

    /// <summary>Ét gennemløb. Giver antallet af møder, der fik et udtræk. Testene kalder det direkte.</summary>
    public async Task<int> RunOnceAsync(CancellationToken stoppingToken)
    {
        var meetings = 0;
        while (meetings < MaxMeetingsPerRun && !voiceActivity.IsAnswering)
        {
            // Hentes for hvert udtræk: et svar, der begynder, annullerer det.
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, voiceActivity.AnswerStarting);
            Managers.MeetingReports.Dtos.LiveSuggestionBatchDto? batch;
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                batch = await scope.ServiceProvider.GetRequiredService<IMeetingReportManager>().ProcessLiveAsync(linked.Token);
            }
            catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
            {
                // Et svar i et møde begyndte. Udtrækket prøves igen ved næste gennemløb.
                logger.LogInformation("Live suggestions paused for an answer in a meeting");
                return meetings;
            }

            if (batch is null)
            {
                return meetings;
            }

            meetings++;
            if (batch.Suggestions.Count > 0)
            {
                await connections.SendToUserAsync(batch.UserId, batch.ToMeetingSuggestionsMessageDto(), stoppingToken);
            }
        }

        return meetings;
    }
}
