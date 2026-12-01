namespace api.Dtos.Projects;

public class ProjectMeetingItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;

    /// <summary>Ready, Recording, Paused eller Stopped.</summary>
    public string Status { get; set; } = string.Empty;

    public DateTime? StartedAt { get; set; }
    public long DurationMs { get; set; }
    public int ParticipantCount { get; set; }
    public string? ReportStatus { get; set; }
    public bool ReportReviewed { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? ProjectId { get; set; }
}
