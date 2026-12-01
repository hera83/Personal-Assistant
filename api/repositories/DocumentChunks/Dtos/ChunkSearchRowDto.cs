namespace api.Repositories.DocumentChunks.Dtos;

/// <summary>En række fra FTS5-tabellen DocumentChunkSearch. Bruges kun inde i DocumentChunkRepository.</summary>
public class ChunkSearchRowDto
{
    public string ChunkId { get; set; } = string.Empty;
    public double Score { get; set; }
}
