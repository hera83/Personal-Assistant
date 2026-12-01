namespace api.Infrastructure.AiAdapters.Dtos;

public class AiModelDetailsDto
{
    public string Name { get; set; } = string.Empty;
    public List<string> Capabilities { get; set; } = [];

    /// <summary>Den største kontekst, modellen kan, i tokens.</summary>
    public int? ContextLength { get; set; }

    public string? ParameterSize { get; set; }
    public string? Quantization { get; set; }
    public string? Family { get; set; }

    /// <summary>KV-cachens opbygning, når serveren oplyser modellens metadata. null, hvis den ikke kan beregnes.</summary>
    public AiKvLayoutDto? KvLayout { get; set; }
}
