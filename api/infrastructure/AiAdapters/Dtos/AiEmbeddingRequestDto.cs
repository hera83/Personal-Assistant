namespace api.Infrastructure.AiAdapters.Dtos;

public class AiEmbeddingRequestDto
{
    public string Model { get; set; } = string.Empty;
    public List<string> Inputs { get; set; } = [];
    public string? KeepAlive { get; set; }

    /// <summary>Kontekstvinduet i tokens (Ollama: num_ctx), så modellen indlæses med rollens kontekst.</summary>
    public int? ContextLength { get; set; }
}
