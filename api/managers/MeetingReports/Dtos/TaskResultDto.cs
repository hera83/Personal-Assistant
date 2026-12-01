using api.Repositories.TaskItems.Dtos;

namespace api.Managers.MeetingReports.Dtos;

public class TaskResultDto
{
    public MeetingReportOutcome Outcome { get; set; }
    public TaskItemDto? Task { get; set; }
    public string? Error { get; set; }
}
