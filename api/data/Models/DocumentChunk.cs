namespace api.Data.Models;

/// <summary>
/// Et afsnit af en fil til søgning og RAG (repositories/DocumentChunks/). Søgeindekset er FTS5-tabellen DocumentChunkSearch,
/// som triggere holder ved lige (migrationen AddDocuments, afvigelsen i api/.claude/CLAUDE.md).
/// </summary>
public class DocumentChunk : EntityBase
{
    public Guid UserId { get; set; }
    public Guid DocumentFileId { get; set; }
    public DocumentFile? DocumentFile { get; set; }

    /// <summary>Afsnittets nummer i filen, fra 1.</summary>
    public int Ordinal { get; set; }

    /// <summary>Den nærmeste overskrift over afsnittet, hvis filen har overskrifter.</summary>
    public string? Heading { get; set; }

    public string Content { get; set; } = string.Empty;
}
