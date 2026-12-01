using api.Data.Models;

namespace api.Repositories.DocumentFiles.Dtos;

public class DocumentFileDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid FolderId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DocumentSource Source { get; set; }
    public DocumentSource ContentSource { get; set; }
    public int Version { get; set; }
    public DateTime ContentUpdatedAt { get; set; }
    public DocumentIndexState IndexState { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? TrashedWithId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
