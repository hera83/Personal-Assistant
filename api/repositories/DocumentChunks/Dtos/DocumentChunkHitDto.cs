using api.Data.Models;

namespace api.Repositories.DocumentChunks.Dtos;

/// <summary>Et afsnit, der matcher en søgning. Score er bm25 fra FTS5: jo lavere, jo bedre.</summary>
public class DocumentChunkHitDto
{
    public Guid ChunkId { get; set; }
    public Guid FileId { get; set; }
    public Guid FolderId { get; set; }
    public string FileName { get; set; } = string.Empty;

    /// <summary>Hvor filen kommer fra. Upload, Mail og Web er indhold udefra (tools.md regel 11).</summary>
    public DocumentSource FileSource { get; set; }

    public int Ordinal { get; set; }
    public string? Heading { get; set; }
    public string Content { get; set; } = string.Empty;
    public double Score { get; set; }
}
