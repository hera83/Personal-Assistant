namespace web.Services.AssistantApi.Dtos.Projects;

/// <summary>En leverance fra et af projektets møder eller samtaler. Kind er ProjectPlan eller PocSpecification, og Status Queued, Generating, Ready eller Failed.</summary>
public class ProjectDeliverableDto
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string KindName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public Guid? FileId { get; set; }
    public bool FileInTrash { get; set; }
    public long? FileSizeBytes { get; set; }
    public Guid? MeetingId { get; set; }
    public string? MeetingTitle { get; set; }
    public Guid? ConversationId { get; set; }
    public string? ConversationTitle { get; set; }
    public string? Error { get; set; }
    public DateTime CreatedAt { get; set; }
}
