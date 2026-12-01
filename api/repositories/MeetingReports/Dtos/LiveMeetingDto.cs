namespace api.Repositories.MeetingReports.Dtos;

/// <summary>Et møde, der optager, til forslagene under mødet (step 17), på tværs af brugere.</summary>
public class LiveMeetingDto
{
    public Guid MeetingId { get; set; }
    public Guid UserId { get; set; }
    public DateTime? StartedAt { get; set; }

    /// <summary>Hvor langt i optagelsen forslagene er fundet. 0, før det første udtræk.</summary>
    public long LiveExtractedMs { get; set; }

    /// <summary>Hvornår forslagene sidst blev fundet. null, før det første udtræk.</summary>
    public DateTime? LiveExtractedAt { get; set; }
}
