namespace api.Data.Models;

/// <summary>Et afsnits embedding (step 25). Ejes af repositories/DocumentChunks/ og slettes med afsnittet.</summary>
public class DocumentChunkEmbedding : EmbeddingVector
{
    public Guid DocumentChunkId { get; set; }
    public DocumentChunk? DocumentChunk { get; set; }
}
