namespace api.Services.OpenAiCompatible.Dtos.Embeddings;

public class EmbeddingItemDto
{
    public int Index { get; set; }
    public float[] Embedding { get; set; } = [];
}
