namespace web.Services.AssistantApi.Dtos.Projects;

public class ProjectMeetingDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? StartedAt { get; set; }
    public long DurationMs { get; set; }
    public int ParticipantCount { get; set; }
    public string? ReportStatus { get; set; }
    public bool ReportReviewed { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? ProjectId { get; set; }

    /// <summary>Kun i Overblik.</summary>
    public string? ProjectName { get; set; }
}
