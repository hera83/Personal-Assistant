using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.Connections;
using api.Managers.MeetingReports.Dtos;
using api.Managers.Meetings;
using api.Repositories.MeetingReports.Dtos;
using api.Repositories.TaskItems.Dtos;
using api.Repositories.TranscriptSegments.Dtos;

namespace api.Managers.MeetingReports;

/// <summary>
/// Forslag til beslutninger og opgaver under mødet (step 17). Baggrundsjobbet kalder ProcessLiveAsync for de møder, der optager: med rollen
/// Dokumentproduktion og referatets format læses transskriptionen siden sidste udtræk (med et minuts overlap), og nye beslutninger og
/// opgaver gemmes som forslag på mødets referat, som har status Live, indtil mødet stopper. Brugeren bekræfter, retter eller afviser dem.
/// Bekræftede forslag bliver i referatet som besluttet, og afviste kommer aldrig med (MeetingReportManager.Generation.cs). Et forslag bliver
/// aldrig til en beslutning af sig selv (step 17, Beslutninger).
/// </summary>
public partial class MeetingReportManager
{
    /// <summary>Udtrækket ser også så langt tilbage, så noget, der blev sagt hen over to udtræk, kommer med.</summary>
    private const long LiveOverlapMs = 60_000;

    /// <summary>Højst så mange nye forslag pr. udtræk.</summary>
    private const int MaxLiveSuggestions = 10;

    /// <summary>Højst så mange kendte punkter (de nyeste) i prompten.</summary>
    private const int MaxKnownInPrompt = 40;

    public async Task<LiveSuggestionBatchDto?> ProcessLiveAsync(CancellationToken cancellationToken = default)
    {
        var now = Now;
        var candidates = await reports.GetLiveMeetingsAsync(cancellationToken);
        foreach (var live in candidates.OrderBy(x => x.LiveExtractedAt ?? x.StartedAt ?? DateTime.MinValue))
        {
            var settings = await userSettings.GetAsync(live.UserId, cancellationToken);
            if (settings.LiveSuggestionMinutes <= 0 || now - (live.LiveExtractedAt ?? live.StartedAt ?? now) < TimeSpan.FromMinutes(settings.LiveSuggestionMinutes))
            {
                continue;
            }

            // Kun når der er sagt noget nyt siden sidste udtræk.
            var transcript = await segments.GetForMeetingAsync(live.UserId, live.MeetingId, cancellationToken);
            if (!transcript.Any(x => x.Speaker == TranscriptSpeaker.Participant && x.EndMs > live.LiveExtractedMs))
            {
                continue;
            }

            return await ExtractLiveAsync(live, transcript, settings.AssistantName, now, cancellationToken);
        }

        return null;
    }

    public async Task<List<LiveSuggestionDto>?> GetSuggestionsAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default)
    {
        if (await meetings.GetByIdAsync(userId, meetingId, cancellationToken) is null)
        {
            return null;
        }

        var decisions = await reports.GetLiveItemsAsync(userId, meetingId, cancellationToken);
        var tasks = await taskItems.GetLiveForMeetingAsync(userId, meetingId, cancellationToken);
        return [.. decisions.Select(x => ToSuggestion(meetingId, x)).Concat(tasks.Select(ToSuggestion)).OrderBy(x => x.SourceMs.Count == 0 ? long.MaxValue : x.SourceMs[0])];
    }

    public async Task<LiveSuggestionResultDto> UpdateSuggestionAsync(Guid userId, Guid id, LiveSuggestionStatus status, EditSuggestionDto? edit,
        CancellationToken cancellationToken = default)
    {
        if (status == LiveSuggestionStatus.Suggested)
        {
            return LiveSuggestionResultDto.Fail(MeetingReportOutcome.Invalid, "Et forslag kan kun bekræftes eller afvises.");
        }

        if (edit is not null && ValidateSuggestion(edit) is { } error)
        {
            return LiveSuggestionResultDto.Fail(MeetingReportOutcome.Invalid, error);
        }

        if (await reports.GetLiveItemAsync(userId, id, cancellationToken) is { } decision)
        {
            if (decision.ReportStatus != MeetingReportStatus.Live)
            {
                return LiveSuggestionResultDto.Fail(MeetingReportOutcome.NotLive, "Mødet er stoppet. Ret beslutningerne i referatet i stedet.");
            }

            var updated = await reports.UpdateLiveItemAsync(userId, id, status, edit is null ? null : MeetingReportPrompts.Clean(edit.Text), cancellationToken);
            return updated is null
                ? LiveSuggestionResultDto.Fail(MeetingReportOutcome.NotFound, "Forslaget findes ikke.")
                : new LiveSuggestionResultDto { Outcome = MeetingReportOutcome.Success, Suggestion = ToSuggestion(decision.MeetingId, updated) };
        }

        var task = await taskItems.GetByIdAsync(userId, id, cancellationToken);
        if (task is not { LiveStatus: not null, MeetingId: { } meetingId })
        {
            return LiveSuggestionResultDto.Fail(MeetingReportOutcome.NotFound, "Forslaget findes ikke.");
        }

        if ((await reports.GetByMeetingAsync(userId, meetingId, cancellationToken))?.Status != MeetingReportStatus.Live)
        {
            return LiveSuggestionResultDto.Fail(MeetingReportOutcome.NotLive, "Mødet er stoppet. Ret opgaverne i referatet i stedet.");
        }

        var changed = await taskItems.UpdateLiveAsync(userId, id, status, edit is null
            ? null
            : new UpdateTaskItemDto
            {
                Title = MeetingReportPrompts.Clean(edit.Text),
                Assignee = Optional(edit.Assignee),
                DueDate = edit.DueDate,
                Origin = MeetingItemOrigin.Decided
            }, cancellationToken);
        return changed is null
            ? LiveSuggestionResultDto.Fail(MeetingReportOutcome.NotFound, "Forslaget findes ikke.")
            : new LiveSuggestionResultDto { Outcome = MeetingReportOutcome.Success, Suggestion = ToSuggestion(changed) };
    }

    /// <summary>
    /// Ét udtræk for et møde. Uden en model til Dokumentproduktion, eller når modellen ikke svarer brugbart, prøves der igen efter intervallet,
    /// og transskriptionen fra sidste udtræk kommer med igen. Annulleres det (et svar i et møde begynder), gemmes intet.
    /// </summary>
    private async Task<LiveSuggestionBatchDto> ExtractLiveAsync(LiveMeetingDto live, IReadOnlyList<TranscriptSegmentDto> transcript, string assistantName,
        DateTime now, CancellationToken cancellationToken)
    {
        var batch = new LiveSuggestionBatchDto { UserId = live.UserId, MeetingId = live.MeetingId };
        var meeting = await meetings.GetByIdAsync(live.UserId, live.MeetingId, cancellationToken);
        var report = meeting is null ? null : await reports.EnsureAsync(live.UserId, live.MeetingId, MeetingReportStatus.Live, cancellationToken);
        if (meeting is null || report is null)
        {
            return batch;
        }

        var selection = await modelRoles.GetSelectionAsync(AiModelRoles.Documents, cancellationToken);
        if (selection is not { ServerIsActive: true })
        {
            await reports.SetLiveExtractedAsync(live.UserId, live.MeetingId, live.LiveExtractedMs, now, cancellationToken);
            return batch;
        }

        var windowStart = Math.Max(0, live.LiveExtractedMs - LiveOverlapMs);
        var lines = MeetingTexts.TranscriptLines(transcript.Where(x => x.EndMs > windowStart), assistantName).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var window = MeetingReportPrompts.LastLines(lines, MeetingReportPrompts.TranscriptBudgetChars(selection.ContextLength));

        var knownDecisions = await reports.GetLiveItemsAsync(live.UserId, live.MeetingId, cancellationToken);
        var knownTasks = await taskItems.GetLiveForMeetingAsync(live.UserId, live.MeetingId, cancellationToken);
        var known = knownDecisions.Select(x => x.Text)
            .Concat(knownTasks.Select(x => x.Title))
            .Concat(meeting.Markers.Where(x => !string.IsNullOrWhiteSpace(x.Text)).Select(x => x.Text!))
            .ToList();
        var context = ReportContext(meeting);
        context.AssistantName = assistantName;
        var lastMs = transcript.Max(x => x.EndMs);
        ReportDraftDto? draft;
        try
        {
            var answer = await AskAsync(selection, MeetingReportPrompts.BuildLiveMessages(context, window, known.TakeLast(MaxKnownInPrompt).ToList()),
                MeetingReportPrompts.LiveMaxTokens, cancellationToken);
            draft = MeetingReportPrompts.ParseLive(answer, transcript.Select(x => x.StartMs).Order().ToList(), Math.Max(meeting.DurationMs, lastMs), context.Date);
        }
        catch (Exception ex) when (ex is AiServerException or ConnectionSecretException)
        {
            logger.LogWarning(ex, "Live suggestions for meeting {MeetingId} failed", live.MeetingId);
            await reports.SetLiveExtractedAsync(live.UserId, live.MeetingId, live.LiveExtractedMs, now, cancellationToken);
            return batch;
        }

        if (draft is null)
        {
            logger.LogWarning("Live suggestions for meeting {MeetingId}: the model did not answer with the format", live.MeetingId);
            await reports.SetLiveExtractedAsync(live.UserId, live.MeetingId, live.LiveExtractedMs, now, cancellationToken);
            return batch;
        }

        MeetingReportPrompts.ClearAssistantAssignee(draft, assistantName, context.Participants);

        // Dubletter springes over: det, der allerede er fundet (også afviste forslag og markeringer), det samme punkt fra samme afsnit med andre
        // ord (minuttet, der overlapper, kommer med igen) og det, der står to gange i svaret.
        var seen = new List<string>(known);
        var decisions = new List<SaveMeetingReportItemDto>();
        foreach (var item in draft.Decisions
                     .Where(item => !seen.Any(x => MeetingReportPrompts.Similar(x, item.Text)) &&
                                    !knownDecisions.Any(x => MeetingReportPrompts.SameItem(x.Text, x.SourceMs, item.Text, item.SourceMs)))
                     .Take(MaxLiveSuggestions))
        {
            seen.Add(item.Text);
            decisions.Add(new SaveMeetingReportItemDto
            {
                Kind = MeetingReportItemKind.Decision,
                Text = item.Text,
                Origin = item.Decided ? MeetingItemOrigin.Decided : MeetingItemOrigin.Suggested,
                SourceMs = item.SourceMs,
                LiveStatus = LiveSuggestionStatus.Suggested
            });
        }

        var tasks = new List<CreateTaskItemDto>();
        foreach (var task in draft.Tasks
                     .Where(task => !seen.Any(x => MeetingReportPrompts.Similar(x, task.Text)) &&
                                    !knownTasks.Any(x => MeetingReportPrompts.SameItem(x.Title, x.SourceMs, task.Text, task.SourceMs)))
                     .Take(MaxLiveSuggestions - decisions.Count))
        {
            seen.Add(task.Text);
            tasks.Add(new CreateTaskItemDto
            {
                Title = task.Text,
                Assignee = task.Assignee,
                DueDate = task.DueDate,
                Origin = task.Decided ? MeetingItemOrigin.Decided : MeetingItemOrigin.Suggested,
                SourceMs = task.SourceMs
            });
        }

        var savedDecisions = await reports.AddLiveItemsAsync(live.UserId, live.MeetingId, decisions, cancellationToken);
        var savedTasks = await taskItems.AddLiveAsync(live.UserId, live.MeetingId, report.Id, tasks, cancellationToken);
        await reports.SetLiveExtractedAsync(live.UserId, live.MeetingId, lastMs, now, cancellationToken);
        batch.Suggestions = [.. savedDecisions.Select(x => ToSuggestion(live.MeetingId, x)), .. savedTasks.Select(ToSuggestion)];

        // Det, deltagerne sagde, logges aldrig (logging.md regel 5).
        logger.LogInformation("Live suggestions for meeting {MeetingId}: {Decisions} decisions and {Tasks} tasks from {Chars} characters, {Known} known",
            live.MeetingId, savedDecisions.Count, savedTasks.Count, window.Length, known.Count);
        return batch;
    }

    private static string? ValidateSuggestion(EditSuggestionDto edit)
    {
        var text = MeetingReportPrompts.Clean(edit.Text);
        return text.Length == 0 ? "Skriv teksten."
            : text.Length > MeetingReportPrompts.MaxItemLength ? $"Teksten må højst være {MeetingReportPrompts.MaxItemLength} tegn."
            : (edit.Assignee?.Trim().Length ?? 0) > MeetingReportPrompts.MaxAssigneeLength ? $"Den ansvarlige må højst være {MeetingReportPrompts.MaxAssigneeLength} tegn."
            : null;
    }

    private static LiveSuggestionDto ToSuggestion(Guid meetingId, MeetingReportItemDto item) => new()
    {
        Id = item.Id,
        MeetingId = meetingId,
        Kind = LiveSuggestionKind.Decision,
        Text = item.Text,
        Decided = item.Origin == MeetingItemOrigin.Decided,
        SourceMs = item.SourceMs,
        Status = item.LiveStatus ?? LiveSuggestionStatus.Suggested
    };

    private static LiveSuggestionDto ToSuggestion(TaskItemDto task) => new()
    {
        Id = task.Id,
        MeetingId = task.MeetingId ?? Guid.Empty,
        Kind = LiveSuggestionKind.Task,
        Text = task.Title,
        Assignee = task.Assignee,
        DueDate = task.DueDate,
        Decided = task.Origin == MeetingItemOrigin.Decided,
        SourceMs = task.SourceMs,
        Status = task.LiveStatus ?? LiveSuggestionStatus.Suggested
    };
}
