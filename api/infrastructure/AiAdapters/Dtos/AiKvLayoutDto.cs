namespace api.Infrastructure.AiAdapters.Dtos;

/// <summary>
/// KV-cachens opbygning for en model, så VRAM kan beregnes ved et kontekstvindue (aiservers.md, Kontekstvindue og VRAM).
/// Lag uden KV-cache (rekurrente lag, konvolutionslag og lag, der deler KV med et andet lag) er ikke med i Groups.
/// </summary>
public class AiKvLayoutDto
{
    public List<AiKvLayerGroupDto> Groups { get; set; } = [];

    /// <summary>Fast tilstand pr. samtidig forespørgsel i bytes, fx SSM- og konvolutionslag i hybride modeller. Vokser ikke med konteksten.</summary>
    public long StateBytes { get; set; }
}
