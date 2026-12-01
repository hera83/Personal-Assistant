namespace api.Repositories.DocumentChunks.Dtos;

public class DocumentChunkDto
{
    public Guid Id { get; set; }
    public Guid DocumentFileId { get; set; }
    public int Ordinal { get; set; }
    public string? Heading { get; set; }
    public string Content { get; set; } = string.Empty;
}
