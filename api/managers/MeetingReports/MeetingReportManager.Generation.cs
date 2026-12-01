using System.Text;
using api.Managers.Notifications;
using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Infrastructure.Connections;
using api.Managers.MeetingReports.Dtos;
using api.Managers.Meetings;
using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.DocumentFolders;
using api.Repositories.MeetingReports.Dtos;
using api.Repositories.Meetings.Dtos;
using api.Repositories.ModelRoles.Dtos;
using api.Repositories.TaskItems.Dtos;

namespace api.Managers.MeetingReports;

/// <summary>
/// Baggrundsjobbet (MeetingReportWorker): referater til stoppede møder, Referat.md, når referatet er ændret, og arbejdet med modeller ét
/// stykke ad gangen: Transskribér igen før referater før leverancer. Et lang møde deles i bidder efter rollens kontekstvindue, som hver
/// giver et referat, og et kald mere samler resuméet og hovedpunkterne. Fejl i et stykke arbejde gemmes på det (som modeloperationerne,
/// aiservers.md regel 11), så brugeren kan se dem og prøve igen.
/// </summary>
public partial class MeetingReportManager
{
    /// <summary>Så mange referater oprettes, og så mange Referat.md skrives, pr. gennemløb.</summary>
    private const int PrepareBatch = 20;

    /// <summary>
    /// Referatet skal have stået stille så længe (MeetingReports:FileDelaySeconds, standard 5), før Referat.md skrives, så flere rettelser i
    /// træk giver én ny version.
    /// </summary>
    private TimeSpan FileDelay => TimeSpan.FromSeconds(Math.Clamp(configuration.GetValue("MeetingReports:FileDelaySeconds", 5), 0, 3600));

    private const string UnexpectedError = "Uventet fejl. Se loggen.";

    public async Task<int> RecoverInterruptedAsync(CancellationToken cancellationToken = default) =>
        await reports.ResetGeneratingAsync(cancellationToken) +
        await meetings.ResetRunningRetranscriptionsAsync(cancellationToken) +
        await deliverables.ResetGeneratingAsync(cancellationToken);

    public async Task<int> PrepareAsync(CancellationToken cancellationToken = default)
    {
        var done = 0;
        foreach (var stopped in await reports.GetStoppedMeetingsWithoutReportAsync(PrepareBatch, cancellationToken))
        {
            if (await meetings.GetByIdAsync(stopped.UserId, stopped.MeetingId, cancellationToken) is { } meeting)
            {
                await EnsureReportAsync(stopped.UserId, meeting, cancellationToken);
                done++;
            }
        }

        foreach (var outdated in await reports.GetOutdatedFilesAsync(Now - FileDelay, PrepareBatch, cancellationToken))
        {
            await WriteReportFileAsync(outdated.UserId, outdated.MeetingId, outdated.UpdatedAt, cancellationToken);
            done++;
        }

        return done;
    }

    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken = default)
    {
        if (await meetings.GetNextRetranscriptionAsync(cancellationToken) is { } retranscription)
        {
            await RunAsync(() => RetranscribeMeetingAsync(retranscription.UserId, retranscription.MeetingId, cancellationToken),
                error => meetings.SetRetranscriptionAsync(retranscription.UserId, retranscription.MeetingId, RetranscriptionStatus.Failed, error, null,
                    CancellationToken.None),
                () => meetings.SetRetranscriptionAsync(retranscription.UserId, retranscription.MeetingId, RetranscriptionStatus.Queued, null, null,
                    CancellationToken.None),
                cancellationToken);
            return true;
        }

        if (await reports.GetNextPendingAsync(cancellationToken) is { } report)
        {
            await RunAsync(() => GenerateReportAsync(report.UserId, report.MeetingId, cancellationToken),
                error => reports.SetStatusAsync(report.UserId, report.MeetingId, MeetingReportStatus.Failed, error, CancellationToken.None),
                () => reports.SetStatusAsync(report.UserId, report.MeetingId, MeetingReportStatus.Pending, null, CancellationToken.None),
                cancellationToken);
            return true;
        }

        if (await deliverables.GetNextQueuedAsync(cancellationToken) is { } deliverable)
        {
            await RunAsync(() => GenerateDeliverableAsync(deliverable.UserId, deliverable.Id, cancellationToken),
                error => deliverables.SetStatusAsync(deliverable.UserId, deliverable.Id, DeliverableStatus.Failed, error, CancellationToken.None),
                () => deliverables.SetStatusAsync(deliverable.UserId, deliverable.Id, DeliverableStatus.Queued, null, CancellationToken.None),
                cancellationToken);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Ét stykke arbejde: en fejl fra en server gemmes med sin besked, alt andet logges og gemmes som "Uventet fejl". Annulleres det, fordi en
    /// tale-samtale eller et møde begynder, kommer det i kø igen, og annulleringen går videre til baggrundsjobbet.
    /// </summary>
    private async Task RunAsync(Func<Task> work, Func<string, Task<bool>> fail, Func<Task<bool>> requeue, CancellationToken cancellationToken)
    {
        try
        {
            await work();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await requeue();
            throw;
        }
        catch (WorkFailedException ex)
        {
            // Et forventet udfald (fx ingen model i rollen): beskeden gemmes og vises til brugeren.
            await fail(ex.Message);
        }
        catch (Exception ex) when (ex is AiServerException or ConnectionSecretException)
        {
            logger.LogWarning(ex, "Meeting report work failed");
            await fail(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Meeting report work failed");
            await fail(UnexpectedError);
        }
    }

    private async Task GenerateReportAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken)
    {
        var meeting = await meetings.GetByIdAsync(userId, meetingId, cancellationToken);
        var existing = await reports.GetByMeetingAsync(userId, meetingId, cancellationToken);
        if (meeting is null || existing is null)
        {
            return;
        }

        var transcript = await segments.GetForMeetingAsync(userId, meetingId, cancellationToken);
        if (transcript.All(x => x.Speaker != TranscriptSpeaker.Participant) && meeting.Notes.Count == 0 && meeting.Markers.Count == 0)
        {
            await reports.SetStatusAsync(userId, meetingId, MeetingReportStatus.Empty, null, cancellationToken);
            return;
        }

        var selection = await DocumentsSelectionAsync(cancellationToken);
        await reports.SetStatusAsync(userId, meetingId, MeetingReportStatus.Generating, null, cancellationToken);

        var settings = await userSettings.GetAsync(userId, cancellationToken);
        var context = ReportContext(meeting);
        context.AssistantName = settings.AssistantName;

        // Forslagene fra mødet (step 17): de bekræftede står i referatet, og de afviste kommer ikke med, heller ikke med andre ord.
        var liveDecisions = await reports.GetLiveItemsAsync(userId, meetingId, cancellationToken);
        var liveTasks = await taskItems.GetLiveForMeetingAsync(userId, meetingId, cancellationToken);
        context.Confirmed = [.. liveDecisions.Where(x => x.LiveStatus == LiveSuggestionStatus.Confirmed).Select(x => x.Text),
            .. liveTasks.Where(x => x.LiveStatus == LiveSuggestionStatus.Confirmed).Select(x => x.Title)];
        context.Rejected = [.. liveDecisions.Where(x => x.LiveStatus == LiveSuggestionStatus.Rejected).Select(x => x.Text),
            .. liveTasks.Where(x => x.LiveStatus == LiveSuggestionStatus.Rejected).Select(x => x.Title)];
        var lines = MeetingTexts.TranscriptLines(transcript, settings.AssistantName).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var starts = transcript.Select(x => x.StartMs).Order().ToList();
        var parts = MeetingReportPrompts.SplitTranscript(lines, MeetingReportPrompts.TranscriptBudgetChars(selection.ContextLength));
        if (parts.Count == 0)
        {
            parts.Add("(Intet blev skrevet ned. Brug brugerens markeringer og noter.)");
        }

        var drafts = new List<ReportDraftDto>();
        for (var i = 0; i < parts.Count; i++)
        {
            var messages = MeetingReportPrompts.BuildReportMessages(context, parts[i], i + 1, parts.Count);
            var answer = await AskAsync(selection, messages, MeetingReportPrompts.ReportMaxTokens, cancellationToken);
            var draft = MeetingReportPrompts.ParseReport(answer, starts, meeting.DurationMs, context.Date);
            if (draft is null)
            {
                // Ét forsøg mere med modellens svar og en påmindelse om formatet (step 16, Beslutninger).
                answer = await AskAsync(selection, MeetingReportPrompts.WithRetry(messages, answer, MeetingReportPrompts.RetryMessage),
                    MeetingReportPrompts.ReportMaxTokens, cancellationToken);
                draft = MeetingReportPrompts.ParseReport(answer, starts, meeting.DurationMs, context.Date);
            }

            if (draft is null)
            {
                await reports.SetStatusAsync(userId, meetingId, MeetingReportStatus.Failed,
                    "Modellen svarede ikke i det aftalte format. Prøv igen, eller vælg en anden model til rollen Dokumentproduktion.", cancellationToken);
                logger.LogWarning("Meeting report for {MeetingId}: the model did not answer with the report format", meetingId);
                return;
            }

            drafts.Add(draft);
        }

        var report = drafts.Count == 1 ? drafts[0] : MeetingReportPrompts.Merge(drafts, await CombineAsync(selection, context, drafts, cancellationToken));
        MeetingReportPrompts.ClearAssistantAssignee(report, settings.AssistantName, context.Participants);

        // Punkter, der ligner et bekræftet eller afvist forslag, springes over: teksten ligner (alle slags), eller det er samme slags punkt fra
        // samme afsnit med ord til fælles (fx en opgave, brugeren har rettet under mødet).
        var handled = context.Confirmed.Concat(context.Rejected).ToList();
        var handledDecisions = liveDecisions.Where(x => x.LiveStatus is LiveSuggestionStatus.Confirmed or LiveSuggestionStatus.Rejected).ToList();
        var handledTasks = liveTasks.Where(x => x.LiveStatus is LiveSuggestionStatus.Confirmed or LiveSuggestionStatus.Rejected).ToList();
        report.Decisions.RemoveAll(x => handled.Any(h => MeetingReportPrompts.Similar(h, x.Text)) ||
                                        handledDecisions.Any(h => MeetingReportPrompts.SameItem(h.Text, h.SourceMs, x.Text, x.SourceMs)));
        report.Tasks.RemoveAll(x => handled.Any(h => MeetingReportPrompts.Similar(h, x.Text)) ||
                                    handledTasks.Any(h => MeetingReportPrompts.SameItem(h.Title, h.SourceMs, x.Text, x.SourceMs)));

        // Opgaverne først, så referatet ikke står som færdigt uden dem.
        await taskItems.ReplaceForReportAsync(userId, meetingId, existing.Id, report.Tasks.Select(x => new CreateTaskItemDto
        {
            Title = x.Text,
            Assignee = x.Assignee,
            DueDate = x.DueDate,
            Origin = x.Decided ? MeetingItemOrigin.Decided : MeetingItemOrigin.Suggested,
            SourceMs = x.SourceMs
        }).ToList(), cancellationToken);
        var generatedAt = Now;
        await reports.SaveGeneratedAsync(userId, meetingId, new GeneratedMeetingReportDto
        {
            Summary = report.Summary,
            AssistantName = settings.AssistantName,
            Model = selection.ModelName,
            GeneratedAt = generatedAt,
            Items =
            [
                .. report.KeyPoints.Select(x => new SaveMeetingReportItemDto { Kind = MeetingReportItemKind.KeyPoint, Text = x, Origin = MeetingItemOrigin.Decided }),
                .. report.Decisions.Select(x => Item(MeetingReportItemKind.Decision, x)),
                .. report.OpenQuestions.Select(x => Item(MeetingReportItemKind.OpenQuestion, x))
            ]
        }, cancellationToken);

        // Det, deltagerne sagde, logges aldrig (logging.md regel 5).
        logger.LogInformation("Meeting report for {MeetingId}: {Parts} parts, {Decisions} decisions, {Tasks} tasks, {Questions} open questions",
            meetingId, parts.Count, report.Decisions.Count, report.Tasks.Count, report.OpenQuestions.Count);

        // Notifikationen om, at referatet er klar (step 19). Jobbet sender den på realtidskanalen og som push.
        await notifications.CreateAsync(NotificationTexts.ReportReady(userId, meetingId, meeting.Title, generatedAt), cancellationToken);
    }

    /// <summary>Resuméet og hovedpunkterne for hele mødet ud fra delene. null, når modellen ikke svarer brugbart to gange (delenes bruges så).</summary>
    private async Task<(string Summary, List<string> KeyPoints)?> CombineAsync(ModelRoleSelectionDto selection, ReportPromptContextDto context,
        IReadOnlyList<ReportDraftDto> drafts, CancellationToken cancellationToken)
    {
        var messages = MeetingReportPrompts.BuildCombineMessages(context, drafts);
        var answer = await AskAsync(selection, messages, MeetingReportPrompts.ReportMaxTokens, cancellationToken);
        return MeetingReportPrompts.ParseCombined(answer) ??
               MeetingReportPrompts.ParseCombined(await AskAsync(selection,
                   MeetingReportPrompts.WithRetry(messages, answer, MeetingReportPrompts.CombineRetryMessage), MeetingReportPrompts.ReportMaxTokens,
                   cancellationToken));
    }

    /// <summary>Mødets oplysninger til prompten i dansk tid.</summary>
    private ReportPromptContextDto ReportContext(MeetingDto meeting)
    {
        var zone = time.LocalTimeZone;
        var started = meeting.StartedAt ?? meeting.CreatedAt;
        return new ReportPromptContextDto
        {
            Title = meeting.Title,
            StartedText = MeetingTexts.StartedText(started, zone),
            DurationText = MeetingTexts.Duration(meeting.DurationMs),
            Date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(started, DateTimeKind.Utc), zone)),
            Participants = meeting.Participants.Select(x => x.Name).ToList(),
            Markers = meeting.Markers
                .Select(x => $"[{MeetingTexts.Timestamp(x.AtMs)}] {(x.Kind == MeetingMarkerKind.Decision ? "Beslutning" : "Opgave")}" +
                             (string.IsNullOrWhiteSpace(x.Text) ? string.Empty : ": " + MeetingReportPrompts.Clean(x.Text)))
                .ToList(),
            Notes = meeting.Notes
                .Select(x => $"[{(x.AtMs is { } at ? MeetingTexts.Timestamp(at) : "–")}] {MeetingReportPrompts.Clean(x.Text)}")
                .ToList()
        };
    }

    /// <summary>Skriver Referat.md i mødets mappe ud fra referatet (en ny version, hvis filen findes, og en ny fil, hvis den er væk).</summary>
    private async Task WriteReportFileAsync(Guid userId, Guid meetingId, DateTime writtenAt, CancellationToken cancellationToken)
    {
        var meeting = await meetings.GetByIdAsync(userId, meetingId, cancellationToken);
        var report = await reports.GetByMeetingAsync(userId, meetingId, cancellationToken);
        if (meeting is null || report is null)
        {
            return;
        }

        if (meeting.FolderId is not { } folderId || await folders.GetByIdAsync(userId, folderId, cancellationToken) is null)
        {
            // Mødets mappe er slettet: referatet findes stadig på mødets side.
            await reports.SetReportFileAsync(userId, meetingId, report.ReportFileId, writtenAt, cancellationToken);
            return;
        }

        var markdown = MeetingReportMarkdown.Build(meeting, report, await taskItems.GetForMeetingAsync(userId, meetingId, cancellationToken), time.LocalTimeZone);
        await using var content = new MemoryStream(Encoding.UTF8.GetBytes(markdown));
        Guid fileId;
        if (report.ReportFileId is { } existingId && await files.GetByIdAsync(userId, existingId, cancellationToken) is not null)
        {
            await files.UpdateContentAsync(userId, existingId, new UpdateDocumentFileContentDto
            {
                ContentType = MeetingReportMarkdown.ContentType,
                Extension = ".md",
                ContentSource = DocumentSource.Meeting,
                Content = content
            }, cancellationToken);
            fileId = existingId;
        }
        else
        {
            var taken = (await files.GetInFolderAsync(userId, folderId, cancellationToken)).Select(x => x.Name)
                .Concat((await folders.GetChildrenAsync(userId, folderId, cancellationToken)).Select(x => x.Name));
            var name = DocumentPath.UniqueName(MeetingReportMarkdown.FileName, taken, isFile: true);
            var created = await files.CreateAsync(userId, new CreateDocumentFileDto
            {
                FolderId = folderId,
                Name = name,
                OriginalFileName = name,
                ContentType = MeetingReportMarkdown.ContentType,
                Extension = ".md",
                // Referatet er lavet ud fra det, deltagerne sagde, så det er indhold udefra (tools.md regel 11).
                Source = DocumentSource.Meeting,
                Content = content
            }, cancellationToken);
            fileId = created.Id;
        }

        await reports.SetReportFileAsync(userId, meetingId, fileId, writtenAt, cancellationToken);
    }

    /// <summary>Rollen Dokumentproduktion med en aktiv server, ellers en fejl, der gemmes på arbejdet.</summary>
    private async Task<ModelRoleSelectionDto> DocumentsSelectionAsync(CancellationToken cancellationToken)
    {
        var selection = await modelRoles.GetSelectionAsync(AiModelRoles.Documents, cancellationToken);
        return selection switch
        {
            null => throw new WorkFailedException(
                "Rollen Dokumentproduktion har ingen model. En administrator kan vælge en under Indstillinger → Modelroller."),
            { ServerIsActive: false } => throw new WorkFailedException(
                "Serveren til Dokumentproduktion er slået fra. En administrator kan slå den til under Indstillinger → AI-servere."),
            _ => selection
        };
    }

    /// <summary>Ét kald til rollens model uden værktøjer og uden tænkning (som baggrundsjobbet for hukommelsen). Svaret samles fra strømmen.</summary>
    private async Task<string> AskAsync(ModelRoleSelectionDto selection, List<AiChatMessageDto> messages, int maxTokens, CancellationToken cancellationToken)
    {
        var adapter = adapters.Get(selection.ServerType);
        var capabilities = adapter.CapabilitiesFor(selection.ServerCapabilities);
        var model = await aiServerModels.GetByIdAsync(selection.AiServerModelId, cancellationToken);
        var request = new AiChatRequestDto
        {
            Model = selection.ModelName,
            Messages = messages,
            Temperature = 0.2,
            MaxTokens = maxTokens,
            ContextLength = capabilities.HasFlag(AiServerCapabilities.ContextInfo) ? selection.ContextLength : null,
            KeepAlive = capabilities.HasFlag(AiServerCapabilities.KeepLoaded) ? selection.KeepAlive : null,
            Think = model?.Capabilities.Contains(AiModelCapabilities.Thinking) == true ? false : null
        };

        var text = new StringBuilder();
        await foreach (var chunk in adapter.ChatStreamAsync(new AiServerConnection(selection.BaseUrl, selection.ApiKey, selection.RequestTimeoutSeconds),
                           request, cancellationToken))
        {
            text.Append(chunk.Content);
        }

        return text.ToString();
    }

    /// <summary>Et stykke arbejde kan ikke laves, og beskeden skal gemmes på det (ikke en programfejl).</summary>
    private sealed class WorkFailedException(string message) : Exception(message);

    private static SaveMeetingReportItemDto Item(MeetingReportItemKind kind, ReportItemDraftDto item) => new()
    {
        Kind = kind,
        Text = item.Text,
        Origin = item.Decided ? MeetingItemOrigin.Decided : MeetingItemOrigin.Suggested,
        SourceMs = item.SourceMs
    };
}
