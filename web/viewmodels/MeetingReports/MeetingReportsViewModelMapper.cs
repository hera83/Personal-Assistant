using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using web.Services.AssistantApi.Dtos.Deliverables;
using web.Services.AssistantApi.Dtos.MeetingReports;
using web.Services.AssistantApi.Dtos.Meetings;
using web.ViewModels.Meetings;

namespace web.ViewModels.MeetingReports;

/// <summary>Rettelserne af referatet, opgaverne, den printvenlige side og tilstanden til js/meeting-details.js (step 16).</summary>
public static class MeetingReportsViewModelMapper
{
    public const string Decision = "Decision";
    public const string OpenQuestion = "OpenQuestion";
    public const string Decided = "Decided";
    public const string Suggested = "Suggested";

    /// <summary>Tomme rækker til nye punkter i formularen.</summary>
    public const int EmptyRows = 3;

    public static EditSummaryMeetingReportsViewModel ToEditSummaryMeetingReportsViewModel(this MeetingReportDto report, MeetingDto meeting) => new()
    {
        MeetingId = meeting.Id,
        MeetingTitle = meeting.Title,
        Summary = report.Summary,
        KeyPoints = string.Join("\n", report.KeyPoints)
    };

    public static UpdateReportSummaryRequestDto ToUpdateReportSummaryRequestDto(this EditSummaryMeetingReportsViewModel model) => new()
    {
        Summary = model.Summary.Trim(),
        KeyPoints = (model.KeyPoints ?? string.Empty).Split('\n').Select(x => x.Trim().TrimStart('-', '*', '•').Trim()).Where(x => x.Length > 0).ToList()
    };

    public static EditItemsMeetingReportsViewModel ToEditItemsMeetingReportsViewModel(this MeetingReportDto report, MeetingDto meeting, string kind)
    {
        var items = kind == Decision ? report.Decisions : report.OpenQuestions;
        var model = new EditItemsMeetingReportsViewModel
        {
            MeetingId = meeting.Id,
            MeetingTitle = meeting.Title,
            Kind = kind,
            Items = items.Select(x => new EditReportItemViewModel
            {
                Text = x.Text,
                Origin = x.Origin,
                Confirmed = x.Confirmed,
                SourceMs = string.Join(",", x.SourceMs.Select(ms => ms.ToString(CultureInfo.InvariantCulture))),
                SourceText = string.Join(", ", x.SourceMs.Select(MeetingsViewModelMapper.Timestamp))
            }).ToList()
        };
        model.Items.AddRange(Enumerable.Range(0, EmptyRows).Select(_ => new EditReportItemViewModel { Origin = Decided }));
        return model.Refill(report.AssistantName);
    }

    /// <summary>Overskriften og valgmulighederne, også når formularen vises igen med en fejl.</summary>
    public static EditItemsMeetingReportsViewModel Refill(this EditItemsMeetingReportsViewModel model, string assistantName)
    {
        model.Heading = model.Kind == Decision ? "Beslutninger" : "Åbne spørgsmål";
        model.HasOrigin = model.Kind == Decision;
        model.OriginOptions = OriginOptions(assistantName);
        foreach (var item in model.Items)
        {
            item.SourceText = string.Join(", ", ParseSourceMs(item.SourceMs).Select(MeetingsViewModelMapper.Timestamp));
        }

        return model;
    }

    public static UpdateReportItemsRequestDto ToUpdateReportItemsRequestDto(this EditItemsMeetingReportsViewModel model) => new()
    {
        Kind = model.Kind,
        Items = model.Items
            .Where(x => !x.Delete && !string.IsNullOrWhiteSpace(x.Text))
            .Select(x => new ReportItemInputDto
            {
                Text = x.Text!.Trim(),
                Origin = x.Origin == Suggested ? Suggested : Decided,
                Confirmed = x.Confirmed && x.Origin != Suggested,
                SourceMs = ParseSourceMs(x.SourceMs)
            })
            .ToList()
    };

    public static AddTaskMeetingReportsViewModel ToAddTaskMeetingReportsViewModel(this MeetingDto meeting, string assistantName) =>
        new AddTaskMeetingReportsViewModel { MeetingId = meeting.Id, MeetingTitle = meeting.Title }.Refill(meeting, assistantName);

    public static AddTaskMeetingReportsViewModel Refill(this AddTaskMeetingReportsViewModel model, MeetingDto meeting, string assistantName)
    {
        model.MeetingTitle = meeting.Title;
        model.Participants = meeting.Participants.Select(x => x.Name).ToList();
        model.OriginOptions = OriginOptions(assistantName);
        return model;
    }

    public static ReportTaskRequestDto ToReportTaskRequestDto(this AddTaskMeetingReportsViewModel model) =>
        TaskRequest(model.Title, model.Assignee, model.DueDate, model.Origin);

    public static EditTaskMeetingReportsViewModel ToEditTaskMeetingReportsViewModel(this ReportTaskDto task, MeetingDto meeting, string assistantName) =>
        new EditTaskMeetingReportsViewModel
        {
            MeetingId = meeting.Id,
            TaskId = task.Id,
            Title = task.Title,
            Assignee = task.Assignee,
            DueDate = task.DueDate,
            Origin = task.Origin
        }.Refill(meeting, assistantName);

    public static EditTaskMeetingReportsViewModel Refill(this EditTaskMeetingReportsViewModel model, MeetingDto meeting, string assistantName)
    {
        model.MeetingTitle = meeting.Title;
        model.Participants = meeting.Participants.Select(x => x.Name).ToList();
        model.OriginOptions = OriginOptions(assistantName);
        return model;
    }

    public static ReportTaskRequestDto ToReportTaskRequestDto(this EditTaskMeetingReportsViewModel model) =>
        TaskRequest(model.Title, model.Assignee, model.DueDate, model.Origin);

    public static SetReportTaskDoneRequestDto ToSetReportTaskDoneRequestDto(bool done) => new() { Done = done };

    public static DecideReportRequestDto ToDecideReportRequestDto(bool retranscribe) => new() { Retranscribe = retranscribe };

    public static PrintMeetingReportsViewModel ToPrintMeetingReportsViewModel(this MeetingReportExportDto export, Guid meetingId, string title) => new()
    {
        MeetingId = meetingId,
        Title = title,
        Markdown = export.Markdown
    };

    public static StateMeetingReportsViewModel ToStateMeetingReportsViewModel(this MeetingReportDto report, List<DeliverableDto> deliverables) => new()
    {
        Status = report.Status,
        Retranscription = report.Retranscription,
        DeliverablesWorking = deliverables.Count(x => x.Status is "Queued" or "Generating")
    };

    private static ReportTaskRequestDto TaskRequest(string title, string? assignee, DateOnly? dueDate, string origin) => new()
    {
        Title = title.Trim(),
        Assignee = string.IsNullOrWhiteSpace(assignee) ? null : assignee.Trim(),
        DueDate = dueDate,
        Origin = origin == Suggested ? Suggested : Decided
    };

    private static List<SelectListItem> OriginOptions(string assistantName) =>
    [
        new("Besluttet", Decided),
        new(MeetingsViewModelMapper.OriginLabel(Suggested, string.IsNullOrWhiteSpace(assistantName) ? "assistenten" : assistantName), Suggested)
    ];

    private static List<long> ParseSourceMs(string? text) =>
        (text ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => long.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out var ms) ? ms : -1)
            .Where(x => x >= 0)
            .Distinct()
            .Take(3)
            .ToList();
}
