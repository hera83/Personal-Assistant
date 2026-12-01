namespace api.Services.LlamaCpp.Dtos.Models;

/// <summary>Hukommelsen for en model i routertilstand med --models-memory-margin. effective er kun sat, når modellen er indlæst.</summary>
public class ModelMemoryDto
{
    public string? Status { get; set; }
    public MemoryEstimateDto? Effective { get; set; }
}
