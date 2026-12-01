namespace web.Services.AssistantApi.Dtos.Projects;

public class AddProjectTaskRequestDto
{
    public string Title { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
}
