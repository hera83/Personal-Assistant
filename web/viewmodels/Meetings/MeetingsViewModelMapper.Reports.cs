using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Deliverables;
using web.Services.AssistantApi.Dtos.Documents;
using web.Services.AssistantApi.Dtos.MeetingReports;
using web.ViewModels.Deliverables;

namespace web.ViewModels.Meetings;

/// <summary>Referatet og leverancerne på mødets side (step 16).</summary>
public static partial class MeetingsViewModelMapper
{
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    /// <summary>Lægger referatet, leverancerne og formularen Lav leverance på mødets side.</summary>
    public static DetailsMeetingsViewModel WithReport(this DetailsMeetingsViewModel model, MeetingReportDto? report, List<DeliverableDto> deliverables,
        DocumentTreeDto? tree)
    {
        model.Report = report is null || report.Status == "None" ? null : report.ToMeetingReportViewModel(model.HasAudio);
        model.Deliverables = deliverables.Select(DeliverablesViewModelMapper.ToDeliverableItemViewModel).ToList();
        model.Deliverables.ForEach(x => x.ReturnMeetingId = model.Id);
        model.NewDeliverable = model.NotStopped ? null : DeliverablesViewModelMapper.NewCreateDeliverablesViewModel(model.Id, model.FolderPath, tree,
            model.ProjectFolderPath);
        model.Working = model.Report?.Working == true || model.Deliverables.Any(x => x.Working);
        return model;
    }

    public static MeetingReportViewModel ToMeetingReportViewModel(this MeetingReportDto report, bool hasAudio)
    {
        var name = string.IsNullOrWhiteSpace(report.AssistantName) ? "assistenten" : report.AssistantName;
        var (phase, label, css) = report.Status switch
        {
            "AwaitingDecision" => ("waiting", "Venter på dit valg", "badge-warning"),
            "Pending" or "Generating" => ("pending", "Laves …", "badge-info"),
            "Failed" => ("failed", "Fejlede", "badge-danger"),
            "Empty" => ("empty", "Intet referat", "badge-warning"),
            _ when report.ReviewedAt is null => ("ready", "Udkast", "badge-warning"),
            _ => ("ready", "Gennemset", "badge-success")
        };
        var retranscribing = report.Retranscription is "Queued" or "Running";
        return new MeetingReportViewModel
        {
            Phase = phase,
            StatusLabel = label,
            StatusClass = css,
            CanEdit = phase is "ready" or "failed" or "empty",
            CanApprove = phase == "ready" && report.ReviewedAt is null,
            CanRegenerate = phase is "ready" or "failed" or "empty",
            CanExport = phase == "ready",
            GeneratedBy = report.Model is null ? null : $"AI-genereret af {name}",
            SummaryParagraphs = report.Summary.Replace("\r\n", "\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
            KeyPoints = report.KeyPoints,
            Decisions = report.Decisions.Select(x => ToItem(x, name, hasAudio)).ToList(),
            OpenQuestions = report.OpenQuestions.Select(x => ToItem(x, name, hasAudio)).ToList(),
            Tasks = report.Tasks.Select(x => ToTask(x, name, hasAudio)).ToList(),
            Error = report.Error,
            ReportFileId = report.ReportFileId,
            CanRetranscribe = report.CanRetranscribe && !retranscribing && phase != "pending",
            RetranscriptionText = report.Retranscription switch
            {
                "Queued" => "Mødet venter på at blive transskriberet igen.",
                "Running" => "Mødet transskriberes igen …",
                "Done" when report.RetranscribedAt is { } at => $"Transskriberet igen {at.ToLocalDisplay()}.",
                "Failed" => "Transskribér igen fejlede: " + report.RetranscriptionError,
                _ => null
            },
            RetranscriptionFailed = report.Retranscription == "Failed",
            Working = phase == "pending" || retranscribing
        };
    }

    /// <summary>Referatets mærke på listen Møder &amp; referater.</summary>
    public static (string? Label, string? Class) ReportListLabel(string? status, bool reviewed) => status switch
    {
        "Ready" when reviewed => ("Referat gennemset", "badge-success"),
        "Ready" => ("Udkast til referat", "badge-warning"),
        "Pending" or "Generating" => ("Referat laves", "badge-info"),
        "AwaitingDecision" => ("Referat venter på dig", "badge-warning"),
        "Failed" => ("Referat fejlede", "badge-danger"),
        _ => (null, null)
    };

    /// <summary>"Besluttet" eller "Foreslået af Mette".</summary>
    public static string OriginLabel(string origin, string assistantName) =>
        origin == "Decided" ? "Besluttet" : $"Foreslået af {assistantName}";

    private static ReportItemViewModel ToItem(ReportItemDto item, string assistantName, bool hasAudio) => new()
    {
        Text = item.Text,
        Decided = item.Origin == "Decided",
        OriginLabel = OriginLabel(item.Origin, assistantName),
        Sources = hasAudio ? item.SourceMs.Select(ToSource).ToList() : []
    };

    private static ReportTaskViewModel ToTask(ReportTaskDto task, string assistantName, bool hasAudio) => new()
    {
        Id = task.Id,
        Title = task.Title,
        Assignee = task.Assignee,
        Initials = task.Assignee is null ? null : Initials(task.Assignee),
        DueText = task.DueDate?.ToString("d. MMM yyyy", Danish),
        IsDone = task.IsDone,
        Decided = task.Origin == "Decided",
        OriginLabel = OriginLabel(task.Origin, assistantName),
        Sources = hasAudio ? task.SourceMs.Select(ToSource).ToList() : []
    };

    private static ReportSourceViewModel ToSource(long ms) => new()
    {
        Timestamp = Timestamp(ms),
        Seconds = Seconds(ms)
    };
}
