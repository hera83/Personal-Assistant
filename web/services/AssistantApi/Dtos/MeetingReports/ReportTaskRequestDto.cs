namespace web.Services.AssistantApi.Dtos.MeetingReports;

/// <summary>En ny eller rettet opgave. Origin er Decided eller Suggested.</summary>
public class ReportTaskRequestDto
{
    public string Title { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
    public string Origin { get; set; } = "Decided";
}
