namespace api.Tools.MeetingReportReading.Dtos;

public class ReportTaskDto
{
    public string Text { get; set; } = string.Empty;
    public string? Assignee { get; set; }

    /// <summary>Fristen som ÅÅÅÅ-MM-DD.</summary>
    public string? Due { get; set; }

    public bool Done { get; set; }
    public bool Decided { get; set; }
}
