namespace api.Dtos.Deliverables;

/// <summary>En leverance. Kind er ProjectPlan eller PocSpecification, og Status Queued, Generating, Ready eller Failed.</summary>
public class DeliverableItemDto
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = string.Empty;

    /// <summary>Typen på dansk, fx "POC-specifikation".</summary>
    public string KindName { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;
    public Guid? MeetingId { get; set; }
    public string? MeetingTitle { get; set; }
    public Guid? ConversationId { get; set; }
    public string? ConversationTitle { get; set; }
    public Guid? FolderId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public Guid? FileId { get; set; }
    public bool FileInTrash { get; set; }
    public long? FileSizeBytes { get; set; }
    public string? Instructions { get; set; }
    public string? Model { get; set; }
    public string? Error { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
