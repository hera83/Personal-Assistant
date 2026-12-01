namespace api.Repositories.DocumentChunks.Dtos;

/// <summary>Et afsnit fra opdelingen af en fil (managers/Knowledge/DocumentChunker).</summary>
public class NewDocumentChunkDto
{
    public int Ordinal { get; set; }
    public string? Heading { get; set; }
    public string Content { get; set; } = string.Empty;
}
