using api.Data.Models;

namespace api.Repositories.MeetingReports.Dtos;

/// <summary>Et forslag under mødet (en beslutning) med mødet og referatets status, så det kun kan ændres, mens mødet optager (step 17).</summary>
public class LiveItemDto
{
    public MeetingReportItemDto Item { get; set; } = new();
    public Guid MeetingId { get; set; }
    public MeetingReportStatus ReportStatus { get; set; }
}
