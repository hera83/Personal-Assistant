namespace web.ViewModels.Projects;

/// <summary>En opgave i projektet: projektets egne og dem fra projektets møder.</summary>
public class ProjectTaskViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public string? Initials { get; set; }
    public string? DueText { get; set; }

    /// <summary>overdue eller today, når fristen er overskredet eller i dag og opgaven ikke er udført, ellers null.</summary>
    public string? DueKind { get; set; }

    public bool IsDone { get; set; }

    /// <summary>Foreslået af assistenten i et referat.</summary>
    public bool Suggested { get; set; }

    public Guid? MeetingId { get; set; }
    public string? MeetingTitle { get; set; }
}
