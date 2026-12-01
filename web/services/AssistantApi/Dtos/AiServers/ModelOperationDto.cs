namespace web.Services.AssistantApi.Dtos.AiServers;

/// <summary>En download, opdatering eller sletning af en model.</summary>
public class ModelOperationDto
{
    public Guid Id { get; set; }
    public Guid AiServerId { get; set; }

    /// <summary>Download, Update eller Delete.</summary>
    public string Kind { get; set; } = string.Empty;

    public string ModelName { get; set; } = string.Empty;

    /// <summary>Queued, Running, Completed, Failed eller Cancelled.</summary>
    public string Status { get; set; } = string.Empty;

    public string? StatusText { get; set; }
    public long? CompletedBytes { get; set; }
    public long? TotalBytes { get; set; }
    public bool CancelRequested { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public string? Error { get; set; }
    public DateTime CreatedAt { get; set; }
}
