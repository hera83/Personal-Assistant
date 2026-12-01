namespace api.Dtos.Projects;

public class ProjectTaskItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
    public bool IsDone { get; set; }

    /// <summary>Decided eller Suggested.</summary>
    public string Origin { get; set; } = string.Empty;

    /// <summary>Mødet, opgaven kommer fra, eller null for projektets egne opgaver.</summary>
    public Guid? MeetingId { get; set; }

    public string? MeetingTitle { get; set; }
    public Guid? ProjectId { get; set; }
    public string? ProjectName { get; set; }
}
