namespace web.Services.AssistantApi.Dtos.MeetingReports;

public class UpdateReportSummaryRequestDto
{
    public string Summary { get; set; } = string.Empty;
    public List<string> KeyPoints { get; set; } = [];
}
