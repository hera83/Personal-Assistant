namespace api.Services.Ollama.Dtos.Embeddings;

public class EmbedResponseDto
{
    public List<float[]> Embeddings { get; set; } = [];
}
