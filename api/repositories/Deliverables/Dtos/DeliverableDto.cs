using api.Data.Models;

namespace api.Repositories.Deliverables.Dtos;

public class DeliverableDto
{
    public Guid Id { get; set; }
    public DeliverableKind Kind { get; set; }
    public DeliverableStatus Status { get; set; }
    public Guid? MeetingId { get; set; }
    public string? MeetingTitle { get; set; }
    public Guid? ConversationId { get; set; }
    public string? ConversationTitle { get; set; }
    public Guid? FolderId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public Guid? FileId { get; set; }

    /// <summary>Filen ligger i papirkurven.</summary>
    public bool FileInTrash { get; set; }

    public long? FileSizeBytes { get; set; }
    public string? Instructions { get; set; }
    public string? Model { get; set; }
    public string? Error { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
