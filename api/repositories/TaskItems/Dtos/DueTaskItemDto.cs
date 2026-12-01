namespace api.Repositories.TaskItems.Dtos;

/// <summary>En åben opgave med frist til jobbet (step 19), med brugeren og projektet (også gennem mødet).</summary>
public class DueTaskItemDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateOnly DueDate { get; set; }
    public Guid? MeetingId { get; set; }
    public Guid? ProjectId { get; set; }
}
