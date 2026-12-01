namespace api.Repositories.MeetingReports.Dtos;

/// <summary>Et stoppet møde, der endnu ikke har et referat.</summary>
public class MeetingWithoutReportDto
{
    public Guid MeetingId { get; set; }
    public Guid UserId { get; set; }
}
