using api.Data.Models;

namespace api.Managers.MeetingReports.Dtos;

public class EditTaskDto
{
    public string Title { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
    public MeetingItemOrigin Origin { get; set; } = MeetingItemOrigin.Decided;
}
