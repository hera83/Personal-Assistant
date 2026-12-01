namespace api.Data.Models;

/// <summary>En godkendt hukommelses embedding (step 25). Ejes af repositories/MemoryItems/, slettes med hukommelsen og beregnes igen, når teksten rettes.</summary>
public class MemoryItemEmbedding : EmbeddingVector
{
    public Guid MemoryItemId { get; set; }
    public MemoryItem? MemoryItem { get; set; }
}
