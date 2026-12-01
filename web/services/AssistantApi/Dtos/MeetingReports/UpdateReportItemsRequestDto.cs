namespace web.Services.AssistantApi.Dtos.MeetingReports;

/// <summary>Alle beslutninger (Decision) eller alle åbne spørgsmål (OpenQuestion).</summary>
public class UpdateReportItemsRequestDto
{
    public string Kind { get; set; } = string.Empty;
    public List<ReportItemInputDto> Items { get; set; } = [];
}
