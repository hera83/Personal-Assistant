namespace api.Infrastructure.AiAdapters.Dtos;

/// <summary>En model på serveren.</summary>
public class AiModelDto
{
    public string Name { get; set; } = string.Empty;
    public long? SizeBytes { get; set; }
    public string? ParameterSize { get; set; }
    public string? Quantization { get; set; }
    public string? Family { get; set; }
    public DateTime? ModifiedAt { get; set; }

    /// <summary>Den største kontekst i tokens, hvis serveren oplyser den i listen.</summary>
    public int? ContextLength { get; set; }

    /// <summary>Evnerne, hvis serveren oplyser dem i listen. Ellers tom (hent dem med modeldetaljer).</summary>
    public List<string> Capabilities { get; set; } = [];
}
