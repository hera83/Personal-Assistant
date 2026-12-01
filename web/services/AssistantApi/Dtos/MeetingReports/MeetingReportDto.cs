namespace web.Services.AssistantApi.Dtos.MeetingReports;

/// <summary>
/// Mødets referat (api's MeetingReports/Get). Status er None (mødet optager), AwaitingDecision, Pending, Generating, Ready, Failed eller
/// Empty. Retranscription er None, Queued, Running, Done eller Failed.
/// </summary>
public class MeetingReportDto
{
    public Guid MeetingId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public List<string> KeyPoints { get; set; } = [];
    public List<ReportItemDto> Decisions { get; set; } = [];
    public List<ReportItemDto> OpenQuestions { get; set; } = [];
    public List<ReportTaskDto> Tasks { get; set; } = [];
    public string AssistantName { get; set; } = string.Empty;
    public string? Model { get; set; }
    public DateTime? GeneratedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? Error { get; set; }
    public Guid? ReportFileId { get; set; }
    public string Retranscription { get; set; } = string.Empty;
    public DateTime? RetranscribedAt { get; set; }
    public string? RetranscriptionError { get; set; }
    public bool CanRetranscribe { get; set; }
}
