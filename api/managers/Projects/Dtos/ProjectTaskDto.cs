namespace api.Managers.Projects.Dtos;

/// <summary>En opgave, der oprettes i et projekt (siden og værktøjet Opret opgave).</summary>
public class ProjectTaskDto
{
    public string Title { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
}
