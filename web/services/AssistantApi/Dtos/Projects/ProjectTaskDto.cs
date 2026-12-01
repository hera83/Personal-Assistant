namespace web.Services.AssistantApi.Dtos.Projects;

public class ProjectTaskDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
    public bool IsDone { get; set; }
    public string Origin { get; set; } = string.Empty;
    public Guid? MeetingId { get; set; }
    public string? MeetingTitle { get; set; }
    public Guid? ProjectId { get; set; }
    public string? ProjectName { get; set; }
}
