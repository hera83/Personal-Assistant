using api.Repositories.TaskItems.Dtos;

namespace api.Managers.Projects.Dtos;

public class ProjectTaskResultDto
{
    public ProjectOutcome Outcome { get; set; }
    public TaskItemDto? Task { get; set; }
    public string? Error { get; set; }
    public string? Field { get; set; }
}
