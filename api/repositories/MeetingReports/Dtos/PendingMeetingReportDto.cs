namespace api.Repositories.MeetingReports.Dtos;

/// <summary>Et referat i kø til baggrundsjobbet.</summary>
public class PendingMeetingReportDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid MeetingId { get; set; }
}
