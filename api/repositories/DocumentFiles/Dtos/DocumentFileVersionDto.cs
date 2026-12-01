using api.Data.Models;

namespace api.Repositories.DocumentFiles.Dtos;

public class DocumentFileVersionDto
{
    public Guid Id { get; set; }
    public Guid DocumentFileId { get; set; }
    public int Version { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DocumentSource ContentSource { get; set; }
    public DateTime ContentUpdatedAt { get; set; }
}
