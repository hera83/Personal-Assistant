namespace api.Dtos.MeetingReports;

/// <summary>Referatet som Markdown og filnavnet, fx "Referat – Projektmøde.md".</summary>
public class ExportMeetingReportsResponseDto
{
    public string FileName { get; set; } = string.Empty;
    public string Markdown { get; set; } = string.Empty;
}
