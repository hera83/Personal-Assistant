using api.Data.Models;
using api.Extensions;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.Meetings;
using api.Managers.MeetingReports.Dtos;
using api.Managers.MeetingReports.Interfaces;
using api.Repositories.AiServerModels.Interfaces;
using api.Repositories.Conversations.Interfaces;
using api.Repositories.Deliverables.Interfaces;
using api.Repositories.DocumentFiles.Interfaces;
using api.Repositories.DocumentFolders.Interfaces;
using api.Repositories.MeetingReports.Dtos;
using api.Repositories.MeetingReports.Interfaces;
using api.Repositories.Meetings.Dtos;
using api.Repositories.Meetings.Interfaces;
using api.Repositories.ModelRoles.Interfaces;
using api.Repositories.Notifications.Interfaces;
using api.Repositories.Projects.Interfaces;
using api.Repositories.TaskItems.Dtos;
using api.Repositories.TaskItems.Interfaces;
using api.Repositories.TranscriptSegments.Interfaces;
using api.Repositories.UserSettings.Interfaces;

namespace api.Managers.MeetingReports;

/// <summary>
/// Mødereferaterne (step 16): referatet på mødets side, rettelser, godkendelse, opgaver og eksport. Arbejdet med modeller ligger i
/// MeetingReportManager.Generation.cs (referatet og Referat.md), MeetingReportManager.Transcription.cs (Transskribér igen) og
/// MeetingReportManager.Deliverables.cs (leverancer). Referatet er et udkast, indtil brugeren har gennemset det, og kun det, der faktisk
/// blev besluttet, er markeret som besluttet (step 16, Beslutninger).
/// </summary>
public partial class MeetingReportManager(
    IMeetingRepository meetings,
    ITranscriptSegmentRepository segments,
    IMeetingReportRepository reports,
    ITaskItemRepository taskItems,
    IDeliverableRepository deliverables,
    IDocumentFolderRepository folders,
    IDocumentFileRepository files,
    IConversationRepository conversations,
    IModelRoleRepository modelRoles,
    IAiServerModelRepository aiServerModels,
    IUserSettingRepository userSettings,
    IProjectRepository projects,
    INotificationRepository notifications,
    AiAdapterFactory adapters,
    MeetingSegmenters segmenters,
    IConfiguration configuration,
    TimeProvider time,
    ILogger<MeetingReportManager> logger) : IMeetingReportManager
{
    private DateTime Now => time.GetUtcNow().UtcDateTime;

    public async Task<MeetingReportViewDto?> GetAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default)
    {
        var meeting = await meetings.GetByIdAsync(userId, meetingId, cancellationToken);
        if (meeting is null)
        {
            return null;
        }

        MeetingReportDto? report = null;
        if (meeting.Status == MeetingStatus.Stopped)
        {
            report = await EnsureReportAsync(userId, meeting, cancellationToken);
            meeting = await meetings.GetByIdAsync(userId, meetingId, cancellationToken) ?? meeting;
        }

        return new MeetingReportViewDto
        {
            MeetingId = meetingId,
            Title = meeting.Title,
            StartedAt = meeting.StartedAt,
            DurationMs = meeting.DurationMs,
            Report = report,
            Tasks = await taskItems.GetForMeetingAsync(userId, meetingId, cancellationToken),
            Retranscription = meeting.RetranscriptionStatus,
            RetranscribedAt = meeting.RetranscribedAt,
            RetranscriptionError = meeting.RetranscriptionError,
            CanRetranscribe = await CanRetranscribeAsync(userId, meeting, cancellationToken) is null
        };
    }

    public async Task<MeetingReportResultDto> UpdateSummaryAsync(Guid userId, Guid meetingId, string summary, IReadOnlyList<string> keyPoints,
        CancellationToken cancellationToken = default)
    {
        if (await EditableAsync(userId, meetingId, cancellationToken) is { } notEditable)
        {
            return notEditable;
        }

        var text = (summary ?? string.Empty).Replace("\r\n", "\n").Trim();
        var points = keyPoints.Select(MeetingReportPrompts.Clean).Where(x => x.Length > 0).ToList();
        var error = text.Length == 0 ? "Skriv et resumé."
            : text.Length > MeetingReportPrompts.MaxSummaryLength ? $"Resuméet må højst være {MeetingReportPrompts.MaxSummaryLength} tegn."
            : points.Count > MeetingReportPrompts.MaxKeyPoints ? $"Der må højst være {MeetingReportPrompts.MaxKeyPoints} hovedpunkter."
            : points.Any(x => x.Length > MeetingReportPrompts.MaxItemLength) ? $"Et hovedpunkt må højst være {MeetingReportPrompts.MaxItemLength} tegn."
            : null;
        if (error is not null)
        {
            return MeetingReportResultDto.Fail(MeetingReportOutcome.Invalid, error);
        }

        await reports.UpdateSummaryAsync(userId, meetingId, text, points, cancellationToken);
        return MeetingReportResultDto.Success();
    }

    public async Task<MeetingReportResultDto> UpdateItemsAsync(Guid userId, Guid meetingId, MeetingReportItemKind kind, IReadOnlyList<EditReportItemDto> items,
        CancellationToken cancellationToken = default)
    {
        if (kind == MeetingReportItemKind.KeyPoint)
        {
            return MeetingReportResultDto.Fail(MeetingReportOutcome.Invalid, "Hovedpunkterne rettes sammen med resuméet.");
        }

        if (await EditableAsync(userId, meetingId, cancellationToken) is { } notEditable)
        {
            return notEditable;
        }

        var cleaned = items
            .Select(x => new SaveMeetingReportItemDto
            {
                Kind = kind,
                Text = MeetingReportPrompts.Clean(x.Text),
                // Et åbent spørgsmål er hverken besluttet eller foreslået.
                Origin = kind == MeetingReportItemKind.OpenQuestion ? MeetingItemOrigin.Suggested : x.Origin,
                SourceMs = x.SourceMs.Where(ms => ms >= 0).Distinct().Take(MeetingReportPrompts.MaxSourcesPerItem).ToList(),
                // En beslutning, der blev bekræftet under mødet, beholder det, så referatet ikke laver den om (step 17).
                LiveStatus = x.Confirmed && kind == MeetingReportItemKind.Decision ? LiveSuggestionStatus.Confirmed : null
            })
            .Where(x => x.Text.Length > 0)
            .ToList();
        if (cleaned.Count > MeetingReportPrompts.MaxItems)
        {
            return MeetingReportResultDto.Fail(MeetingReportOutcome.Invalid, $"Der må højst være {MeetingReportPrompts.MaxItems} punkter.");
        }

        if (cleaned.Any(x => x.Text.Length > MeetingReportPrompts.MaxItemLength))
        {
            return MeetingReportResultDto.Fail(MeetingReportOutcome.Invalid, $"Et punkt må højst være {MeetingReportPrompts.MaxItemLength} tegn.");
        }

        await reports.ReplaceItemsAsync(userId, meetingId, kind, cleaned, cancellationToken);
        return MeetingReportResultDto.Success();
    }

    public async Task<MeetingReportResultDto> ApproveAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default)
    {
        var report = await reports.GetByMeetingAsync(userId, meetingId, cancellationToken);
        if (report is null)
        {
            return await MissingAsync(userId, meetingId, cancellationToken);
        }

        if (report.Status != MeetingReportStatus.Ready)
        {
            return MeetingReportResultDto.Fail(MeetingReportOutcome.Busy, "Referatet er ikke færdigt endnu.");
        }

        await reports.SetReviewedAsync(userId, meetingId, Now, cancellationToken);
        return MeetingReportResultDto.Success();
    }

    public async Task<MeetingReportResultDto> RegenerateAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default)
    {
        var report = await reports.GetByMeetingAsync(userId, meetingId, cancellationToken);
        if (report is null)
        {
            return await MissingAsync(userId, meetingId, cancellationToken);
        }

        switch (report.Status)
        {
            case MeetingReportStatus.Live:
                return MeetingReportResultDto.Fail(MeetingReportOutcome.NotStopped, "Referatet laves, når optagelsen er stoppet.");
            case MeetingReportStatus.Generating:
                return MeetingReportResultDto.Fail(MeetingReportOutcome.Busy, "Referatet laves lige nu.");
            case MeetingReportStatus.AwaitingDecision:
                return MeetingReportResultDto.Fail(MeetingReportOutcome.Busy, "Vælg først, om mødet skal transskriberes igen.");
            case MeetingReportStatus.Pending:
                return MeetingReportResultDto.Success();
        }

        await reports.SetStatusAsync(userId, meetingId, MeetingReportStatus.Pending, null, cancellationToken);
        return MeetingReportResultDto.Success();
    }

    public async Task<MeetingReportResultDto> RetranscribeAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default)
    {
        var meeting = await meetings.GetByIdAsync(userId, meetingId, cancellationToken);
        if (meeting is null)
        {
            return MeetingReportResultDto.Fail(MeetingReportOutcome.NotFound, "Mødet findes ikke.");
        }

        if (meeting.Status != MeetingStatus.Stopped)
        {
            return MeetingReportResultDto.Fail(MeetingReportOutcome.NotStopped, "Mødet kan transskriberes igen, når optagelsen er stoppet.");
        }

        if (meeting.RetranscriptionStatus is RetranscriptionStatus.Queued or RetranscriptionStatus.Running)
        {
            return MeetingReportResultDto.Fail(MeetingReportOutcome.Busy, "Mødet transskriberes allerede igen.");
        }

        if (await CanRetranscribeAsync(userId, meeting, cancellationToken) is { } cannot)
        {
            return cannot;
        }

        await meetings.SetRetranscriptionAsync(userId, meetingId, RetranscriptionStatus.Queued, null, null, cancellationToken);
        return MeetingReportResultDto.Success();
    }

    public async Task<MeetingReportResultDto> DecideAsync(Guid userId, Guid meetingId, bool retranscribe, CancellationToken cancellationToken = default)
    {
        var report = await reports.GetByMeetingAsync(userId, meetingId, cancellationToken);
        if (report is null)
        {
            return await MissingAsync(userId, meetingId, cancellationToken);
        }

        if (report.Status != MeetingReportStatus.AwaitingDecision)
        {
            return MeetingReportResultDto.Fail(MeetingReportOutcome.Invalid, "Der er ikke noget at vælge.");
        }

        // Transskriptionen sættes i kø før referatet, så baggrundsjobbet ikke laver referatet først.
        var meeting = await meetings.GetByIdAsync(userId, meetingId, cancellationToken);
        if (retranscribe && meeting is not null && await CanRetranscribeAsync(userId, meeting, cancellationToken) is null)
        {
            await meetings.SetRetranscriptionAsync(userId, meetingId, RetranscriptionStatus.Queued, null, null, cancellationToken);
        }

        await reports.SetStatusAsync(userId, meetingId, MeetingReportStatus.Pending, null, cancellationToken);
        return MeetingReportResultDto.Success();
    }

    public async Task<TaskResultDto> AddTaskAsync(Guid userId, Guid meetingId, EditTaskDto dto, CancellationToken cancellationToken = default)
    {
        if (await meetings.GetByIdAsync(userId, meetingId, cancellationToken) is null)
        {
            return TaskFail(MeetingReportOutcome.NotFound, "Mødet findes ikke.");
        }

        if (ValidateTask(dto) is { } error)
        {
            return TaskFail(MeetingReportOutcome.Invalid, error);
        }

        var task = await taskItems.CreateAsync(userId, new CreateTaskItemDto
        {
            MeetingId = meetingId,
            Title = MeetingReportPrompts.Clean(dto.Title),
            Assignee = Optional(dto.Assignee),
            DueDate = dto.DueDate,
            Origin = dto.Origin
        }, cancellationToken);
        await reports.TouchAsync(userId, meetingId, cancellationToken);
        return new TaskResultDto { Outcome = MeetingReportOutcome.Success, Task = task };
    }

    public async Task<TaskResultDto> UpdateTaskAsync(Guid userId, Guid taskId, EditTaskDto dto, CancellationToken cancellationToken = default)
    {
        if (ValidateTask(dto) is { } error)
        {
            return TaskFail(MeetingReportOutcome.Invalid, error);
        }

        var task = await taskItems.UpdateAsync(userId, taskId, new UpdateTaskItemDto
        {
            Title = MeetingReportPrompts.Clean(dto.Title),
            Assignee = Optional(dto.Assignee),
            DueDate = dto.DueDate,
            Origin = dto.Origin
        }, cancellationToken);
        return await TouchedAsync(userId, task, cancellationToken);
    }

    public async Task<TaskResultDto> SetTaskDoneAsync(Guid userId, Guid taskId, bool done, CancellationToken cancellationToken = default) =>
        await TouchedAsync(userId, await taskItems.SetDoneAsync(userId, taskId, done, Now, cancellationToken), cancellationToken);

    public async Task<bool> DeleteTaskAsync(Guid userId, Guid taskId, CancellationToken cancellationToken = default)
    {
        var task = await taskItems.GetByIdAsync(userId, taskId, cancellationToken);
        if (task is null || !await taskItems.DeleteAsync(userId, taskId, cancellationToken))
        {
            return false;
        }

        if (task.MeetingId is { } meetingId)
        {
            await reports.TouchAsync(userId, meetingId, cancellationToken);
        }

        return true;
    }

    public async Task<MeetingReportExportDto?> ExportAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default)
    {
        var meeting = await meetings.GetByIdAsync(userId, meetingId, cancellationToken);
        var report = await reports.GetByMeetingAsync(userId, meetingId, cancellationToken);
        if (meeting is null || report?.Status != MeetingReportStatus.Ready)
        {
            return null;
        }

        var tasks = await taskItems.GetForMeetingAsync(userId, meetingId, cancellationToken);
        return new MeetingReportExportDto
        {
            FileName = MeetingReportMarkdown.ExportFileName(meeting.Title),
            Markdown = MeetingReportMarkdown.Build(meeting, report, tasks, time.LocalTimeZone)
        };
    }

    public async Task<MeetingReportDocxDto?> ExportDocxAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default)
    {
        var export = await ExportAsync(userId, meetingId, cancellationToken);
        if (export is null)
        {
            return null;
        }

        var title = Path.GetFileNameWithoutExtension(export.FileName);
        return new MeetingReportDocxDto { FileName = title + ".docx", Content = MarkdownDocxWriter.Write(export.Markdown, title) };
    }

    /// <summary>
    /// Opretter referatet til et stoppet møde efter brugerens valg af Transskribér igen, eller giver det, der findes. Ved Altid sættes
    /// transskriptionen i kø før referatet, så baggrundsjobbet ikke laver referatet ud fra den gamle transskription først.
    /// </summary>
    private async Task<MeetingReportDto?> EnsureReportAsync(Guid userId, MeetingDto meeting, CancellationToken cancellationToken)
    {
        var existing = await reports.GetByMeetingAsync(userId, meeting.Id, cancellationToken);
        if (existing is not null && existing.Status != MeetingReportStatus.Live)
        {
            return existing;
        }

        var mode = (await userSettings.GetAsync(userId, cancellationToken)).RetranscribeMode;
        var canRetranscribe = mode != RetranscribeMode.Never && await CanRetranscribeAsync(userId, meeting, cancellationToken) is null;
        if (canRetranscribe && mode == RetranscribeMode.Always && meeting.RetranscriptionStatus == RetranscriptionStatus.None)
        {
            await meetings.SetRetranscriptionAsync(userId, meeting.Id, RetranscriptionStatus.Queued, null, null, cancellationToken);
        }

        var status = canRetranscribe && mode == RetranscribeMode.Ask ? MeetingReportStatus.AwaitingDecision : MeetingReportStatus.Pending;
        if (existing is not null)
        {
            // Referatet havde kun forslagene fra mødet (step 17). Nu laves det rigtige referat, og forslagene bliver.
            await reports.SetStatusAsync(userId, meeting.Id, status, null, cancellationToken);
            return await reports.GetByMeetingAsync(userId, meeting.Id, cancellationToken);
        }

        return await reports.EnsureAsync(userId, meeting.Id, status, cancellationToken);
    }

    /// <summary>null, når mødet kan transskriberes igen: det har lyd uden for papirkurven, og rollen Transskription har en aktiv model.</summary>
    private async Task<MeetingReportResultDto?> CanRetranscribeAsync(Guid userId, MeetingDto meeting, CancellationToken cancellationToken)
    {
        if (meeting.AudioFileId is not { } audioId || await files.GetByIdAsync(userId, audioId, cancellationToken) is null)
        {
            return MeetingReportResultDto.Fail(MeetingReportOutcome.NoAudio, "Mødet har ingen lyd (eller den ligger i papirkurven), så det kan ikke transskriberes igen.");
        }

        var selection = await modelRoles.GetSelectionAsync(AiModelRoles.Transcription, cancellationToken);
        return selection is { ServerIsActive: true }
            ? null
            : MeetingReportResultDto.Fail(MeetingReportOutcome.NoTranscriptionModel,
                selection is null
                    ? "Rollen Transskription har ingen model. En administrator kan vælge en under Indstillinger → Modelroller."
                    : "Serveren til Transskription er slået fra.");
    }

    /// <summary>null, når referatet kan rettes: det er færdigt, eller der er intet at lave referat af, eller det fejlede.</summary>
    private async Task<MeetingReportResultDto?> EditableAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken)
    {
        var report = await reports.GetByMeetingAsync(userId, meetingId, cancellationToken);
        return report is null ? await MissingAsync(userId, meetingId, cancellationToken)
            : report.Status is MeetingReportStatus.Ready or MeetingReportStatus.Empty or MeetingReportStatus.Failed ? null
            : report.Status == MeetingReportStatus.Live ? MeetingReportResultDto.Fail(MeetingReportOutcome.NotStopped, "Referatet laves, når optagelsen er stoppet.")
            : report.Status == MeetingReportStatus.AwaitingDecision
                ? MeetingReportResultDto.Fail(MeetingReportOutcome.Busy, "Vælg først, om mødet skal transskriberes igen.")
                : MeetingReportResultDto.Fail(MeetingReportOutcome.Busy, "Referatet laves lige nu. Prøv igen, når det er færdigt.");
    }

    /// <summary>Intet referat: mødet findes ikke, eller det optager stadig.</summary>
    private async Task<MeetingReportResultDto> MissingAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken)
    {
        var meeting = await meetings.GetByIdAsync(userId, meetingId, cancellationToken);
        if (meeting is null)
        {
            return MeetingReportResultDto.Fail(MeetingReportOutcome.NotFound, "Mødet findes ikke.");
        }

        if (meeting.Status != MeetingStatus.Stopped)
        {
            return MeetingReportResultDto.Fail(MeetingReportOutcome.NotStopped, "Referatet laves, når optagelsen er stoppet.");
        }

        // Baggrundsjobbet har ikke nået at oprette referatet endnu.
        await EnsureReportAsync(userId, meeting, cancellationToken);
        return MeetingReportResultDto.Fail(MeetingReportOutcome.Busy, "Referatet laves lige nu. Prøv igen, når det er færdigt.");
    }

    private async Task<TaskResultDto> TouchedAsync(Guid userId, TaskItemDto? task, CancellationToken cancellationToken)
    {
        if (task is null)
        {
            return TaskFail(MeetingReportOutcome.NotFound, "Opgaven findes ikke.");
        }

        if (task.MeetingId is { } meetingId)
        {
            await reports.TouchAsync(userId, meetingId, cancellationToken);
        }

        return new TaskResultDto { Outcome = MeetingReportOutcome.Success, Task = task };
    }

    private static string? ValidateTask(EditTaskDto dto)
    {
        var title = MeetingReportPrompts.Clean(dto.Title);
        return title.Length == 0 ? "Skriv opgaven."
            : title.Length > MeetingReportPrompts.MaxItemLength ? $"Opgaven må højst være {MeetingReportPrompts.MaxItemLength} tegn."
            : (dto.Assignee?.Trim().Length ?? 0) > MeetingReportPrompts.MaxAssigneeLength ? $"Den ansvarlige må højst være {MeetingReportPrompts.MaxAssigneeLength} tegn."
            : null;
    }

    private static string? Optional(string? text) => MeetingReportPrompts.Clean(text) is { Length: > 0 } value ? value : null;

    private static TaskResultDto TaskFail(MeetingReportOutcome outcome, string error) => new() { Outcome = outcome, Error = error };
}
