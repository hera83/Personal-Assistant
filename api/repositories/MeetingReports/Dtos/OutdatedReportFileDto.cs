namespace api.Repositories.MeetingReports.Dtos;

/// <summary>Et referat, hvor Referat.md skal skrives igen. UpdatedAt er det, filen bliver skrevet ud fra.</summary>
public class OutdatedReportFileDto
{
    public Guid UserId { get; set; }
    public Guid MeetingId { get; set; }
    public DateTime UpdatedAt { get; set; }
}
