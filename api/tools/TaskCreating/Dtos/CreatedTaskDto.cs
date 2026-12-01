namespace api.Tools.TaskCreating.Dtos;

public class CreatedTaskDto
{
    public Guid TaskId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Assignee { get; set; }

    /// <summary>Fristen som ÅÅÅÅ-MM-DD, eller null.</summary>
    public string? DueDate { get; set; }

    public string Project { get; set; } = string.Empty;
}
