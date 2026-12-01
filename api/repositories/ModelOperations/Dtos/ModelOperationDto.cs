using api.Data.Models;

namespace api.Repositories.ModelOperations.Dtos;

public class ModelOperationDto
{
    public Guid Id { get; set; }
    public Guid AiServerId { get; set; }
    public ModelOperationKind Kind { get; set; }
    public string ModelName { get; set; } = string.Empty;
    public ModelOperationStatus Status { get; set; }
    public string? StatusText { get; set; }
    public long? CompletedBytes { get; set; }
    public long? TotalBytes { get; set; }
    public bool CancelRequested { get; set; }
    public Guid? RequestedByUserId { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public string? Error { get; set; }
    public DateTime CreatedAt { get; set; }
}
