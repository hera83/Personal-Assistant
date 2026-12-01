namespace api.Repositories.Meetings.Dtos;

/// <summary>Optagelsen er stoppet: længden og filerne i mødets mappe.</summary>
public class CompleteMeetingRecordingDto
{
    public DateTime EndedAt { get; set; }
    public long DurationMs { get; set; }
    public Guid? AudioFileId { get; set; }
    public Guid? TranscriptFileId { get; set; }

    /// <summary>En ny mappe, når mødets mappe er slettet imens, ellers null.</summary>
    public Guid? FolderId { get; set; }
}
