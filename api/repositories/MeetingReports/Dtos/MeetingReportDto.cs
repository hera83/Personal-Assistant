using api.Data.Models;

namespace api.Repositories.MeetingReports.Dtos;

public class MeetingReportDto
{
    public Guid Id { get; set; }
    public Guid MeetingId { get; set; }
    public MeetingReportStatus Status { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string AssistantName { get; set; } = string.Empty;
    public string? Model { get; set; }
    public DateTime? GeneratedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? Error { get; set; }
    public Guid? ReportFileId { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>Hovedpunkter, beslutninger og åbne spørgsmål sorteret efter type og rækkefølge.</summary>
    public List<MeetingReportItemDto> Items { get; set; } = [];
}
