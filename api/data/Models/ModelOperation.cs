namespace api.Data.Models;

/// <summary>Download, opdatering eller sletning af en model på en AI-server. Kører i baggrunden (ModelOperationWorker).</summary>
public class ModelOperation : EntityBase
{
    public Guid AiServerId { get; set; }
    public AiServer? AiServer { get; set; }

    public ModelOperationKind Kind { get; set; }
    public string ModelName { get; set; } = string.Empty;
    public ModelOperationStatus Status { get; set; } = ModelOperationStatus.Queued;

    /// <summary>Serverens seneste statustekst, fx "pulling manifest".</summary>
    public string? StatusText { get; set; }

    public long? CompletedBytes { get; set; }
    public long? TotalBytes { get; set; }
    public bool CancelRequested { get; set; }
    public Guid? RequestedByUserId { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public string? Error { get; set; }
}
