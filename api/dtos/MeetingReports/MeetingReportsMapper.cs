using api.Data.Models;
using api.Managers.MeetingReports.Dtos;
using api.Repositories.MeetingReports.Dtos;
using api.Repositories.TaskItems.Dtos;

namespace api.Dtos.MeetingReports;

public static class MeetingReportsMapper
{
    public static GetMeetingReportsResponseDto ToGetMeetingReportsResponseDto(this MeetingReportViewDto view)
    {
        var report = view.Report;
        return new GetMeetingReportsResponseDto
        {
            MeetingId = view.MeetingId,
            Status = report?.Status.ToString() ?? "None",
            Summary = report?.Summary ?? string.Empty,
            KeyPoints = report?.Items.Where(x => x.Kind == MeetingReportItemKind.KeyPoint).Select(x => x.Text).ToList() ?? [],
            Decisions = Items(report, MeetingReportItemKind.Decision),
            OpenQuestions = Items(report, MeetingReportItemKind.OpenQuestion),
            Tasks = view.Tasks.Select(x => x.Fill(new ReportTaskItemDto())).ToList(),
            AssistantName = report?.AssistantName ?? string.Empty,
            Model = report?.Model,
            GeneratedAt = report?.GeneratedAt,
            ReviewedAt = report?.ReviewedAt,
            Error = report?.Error,
            ReportFileId = report?.ReportFileId,
            Retranscription = view.Retranscription.ToString(),
            RetranscribedAt = view.RetranscribedAt,
            RetranscriptionError = view.RetranscriptionError,
            CanRetranscribe = view.CanRetranscribe
        };
    }

    public static T Fill<T>(this TaskItemDto task, T dto) where T : ReportTaskItemDto
    {
        dto.Id = task.Id;
        dto.Title = task.Title;
        dto.Assignee = task.Assignee;
        dto.DueDate = task.DueDate;
        dto.IsDone = task.IsDone;
        dto.DoneAt = task.DoneAt;
        dto.Origin = task.Origin.ToString();
        dto.SourceMs = task.SourceMs;
        dto.FromReport = task.MeetingReportId is not null;
        return dto;
    }

    public static List<EditReportItemDto> ToEditReportItemDtos(this UpdateItemsMeetingReportsRequestDto request) =>
        request.Items.Select(x => new EditReportItemDto
        {
            Text = x.Text,
            Origin = Enum.Parse<MeetingItemOrigin>(x.Origin),
            SourceMs = x.SourceMs,
            Confirmed = x.Confirmed
        }).ToList();

    public static MeetingReportItemKind ToKind(this UpdateItemsMeetingReportsRequestDto request) => Enum.Parse<MeetingReportItemKind>(request.Kind);

    public static EditTaskDto ToEditTaskDto(this AddTaskMeetingReportsRequestDto request) => new()
    {
        Title = request.Title,
        Assignee = request.Assignee,
        DueDate = request.DueDate,
        Origin = Enum.Parse<MeetingItemOrigin>(request.Origin)
    };

    public static EditTaskDto ToEditTaskDto(this UpdateTaskMeetingReportsRequestDto request) => new()
    {
        Title = request.Title,
        Assignee = request.Assignee,
        DueDate = request.DueDate,
        Origin = Enum.Parse<MeetingItemOrigin>(request.Origin)
    };

    public static ExportMeetingReportsResponseDto ToExportMeetingReportsResponseDto(this MeetingReportExportDto export) =>
        new() { FileName = export.FileName, Markdown = export.Markdown };

    public static GetSuggestionsMeetingReportsResponseDto ToGetSuggestionsMeetingReportsResponseDto(this LiveSuggestionDto suggestion) =>
        Fill(new GetSuggestionsMeetingReportsResponseDto(), suggestion);

    public static ConfirmSuggestionMeetingReportsResponseDto ToConfirmSuggestionMeetingReportsResponseDto(this LiveSuggestionDto suggestion) =>
        Fill(new ConfirmSuggestionMeetingReportsResponseDto(), suggestion);

    /// <summary>Brugerens rettelse, eller null, når forslaget bekræftes, som det er.</summary>
    public static EditSuggestionDto? ToEditSuggestionDto(this ConfirmSuggestionMeetingReportsRequestDto request) =>
        request.Text is null ? null : new EditSuggestionDto { Text = request.Text, Assignee = request.Assignee, DueDate = request.DueDate };

    private static T Fill<T>(T dto, LiveSuggestionDto suggestion) where T : SuggestionItemDto
    {
        dto.Id = suggestion.Id;
        dto.MeetingId = suggestion.MeetingId;
        dto.Kind = suggestion.Kind.ToString();
        dto.Text = suggestion.Text;
        dto.Assignee = suggestion.Assignee;
        dto.DueDate = suggestion.DueDate;
        dto.Decided = suggestion.Decided;
        dto.SourceMs = suggestion.SourceMs;
        dto.Status = suggestion.Status.ToString();
        return dto;
    }

    private static List<ReportItemDto> Items(MeetingReportDto? report, MeetingReportItemKind kind) =>
        report?.Items.Where(x => x.Kind == kind).Select(x => new ReportItemDto
        {
            Id = x.Id,
            Text = x.Text,
            Origin = x.Origin.ToString(),
            SourceMs = x.SourceMs,
            Confirmed = x.LiveStatus == LiveSuggestionStatus.Confirmed
        }).ToList() ?? [];
}
