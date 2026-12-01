namespace api.Services.OpenAiCompatible.Dtos.Embeddings;

/// <summary>POST /v1/embeddings.</summary>
public class EmbeddingsRequestDto
{
    public string Model { get; set; } = string.Empty;
    public List<string> Input { get; set; } = [];
}
