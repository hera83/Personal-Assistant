namespace api.Services.LlamaCpp.Dtos.Models;

/// <summary>
/// GET /v1/models. Med én model er der ét element med meta (null, mens modellen indlæses). I routertilstand er der et element
/// pr. model med status og context_length. Svaret har også et Ollama-agtigt "models"-felt, som ikke bruges.
/// </summary>
public class ModelsResponseDto
{
    public List<ModelItemDto> Data { get; set; } = [];
}
