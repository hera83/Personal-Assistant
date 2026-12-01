using api.Data.Models;

namespace api.Repositories.TaskItems.Dtos;

/// <summary>Brugerens rettelse. Kildesporene og om opgaven kom fra referatet ændres ikke.</summary>
public class UpdateTaskItemDto
{
    public string Title { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
    public MeetingItemOrigin Origin { get; set; }
}
