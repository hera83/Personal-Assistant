namespace api.Dtos.Projects;

/// <summary>En leverance fra et af projektets møder eller samtaler.</summary>
public class ProjectDeliverableItemDto
{
    public Guid Id { get; set; }

    /// <summary>ProjectPlan eller PocSpecification.</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>"Projektplan" eller "POC-specifikation".</summary>
    public string KindName { get; set; } = string.Empty;

    /// <summary>Queued, Generating, Ready eller Failed.</summary>
    public string Status { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;
    public Guid? FileId { get; set; }

    /// <summary>Filen ligger i papirkurven.</summary>
    public bool FileInTrash { get; set; }

    public long? FileSizeBytes { get; set; }
    public Guid? MeetingId { get; set; }
    public string? MeetingTitle { get; set; }
    public Guid? ConversationId { get; set; }
    public string? ConversationTitle { get; set; }
    public string? Error { get; set; }
    public DateTime CreatedAt { get; set; }
}
