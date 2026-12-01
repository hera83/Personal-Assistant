namespace api.Managers.MeetingReports.Dtos;

/// <summary>Referatet som Markdown til download og den printvenlige side.</summary>
public class MeetingReportExportDto
{
    public string FileName { get; set; } = string.Empty;
    public string Markdown { get; set; } = string.Empty;
}
