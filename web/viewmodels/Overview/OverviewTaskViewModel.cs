namespace web.ViewModels.Overview;

/// <summary>En åben opgave i Overblik med projektet eller mødet, den hører til.</summary>
public class OverviewTaskViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public string? Initials { get; set; }
    public string? DueText { get; set; }

    /// <summary>overdue eller today, ellers null.</summary>
    public string? DueKind { get; set; }

    public Guid? ProjectId { get; set; }
    public string? ProjectName { get; set; }
    public Guid? MeetingId { get; set; }
    public string? MeetingTitle { get; set; }
}
