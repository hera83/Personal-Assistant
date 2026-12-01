namespace api.Services.Ollama.Dtos.Embeddings;

/// <summary>POST /api/embed.</summary>
public class EmbedRequestDto
{
    public string Model { get; set; } = string.Empty;
    public List<string> Input { get; set; } = [];
    public string? KeepAlive { get; set; }
    public EmbedOptionsDto? Options { get; set; }
}
