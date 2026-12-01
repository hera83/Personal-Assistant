namespace web.Services.AssistantApi.Dtos.MeetingReports;

public class ReportTaskDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
    public bool IsDone { get; set; }
    public DateTime? DoneAt { get; set; }
    public string Origin { get; set; } = string.Empty;
    public List<long> SourceMs { get; set; } = [];
    public bool FromReport { get; set; }
}
