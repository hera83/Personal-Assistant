namespace api.Services.LmStudio.Dtos.Models;

public class ModelItemDto
{
    /// <summary>"llm", "embedding" eller "decision".</summary>
    public string? Type { get; set; }

    /// <summary>Modellens id i load, chat og model, fx "google/gemma-4-26b-a4b".</summary>
    public string Key { get; set; } = string.Empty;

    public string? DisplayName { get; set; }

    /// <summary>Fx "gemma4". null for embeddings-modeller.</summary>
    public string? Architecture { get; set; }

    public QuantizationDto? Quantization { get; set; }

    /// <summary>Størrelsen på disken.</summary>
    public long? SizeBytes { get; set; }

    /// <summary>Fx "26B-A4B" eller "7B".</summary>
    public string? ParamsString { get; set; }

    /// <summary>De indlæste instanser med deres kontekstvindue. Tom, når modellen ikke er indlæst.</summary>
    public List<LoadedInstanceDto> LoadedInstances { get; set; } = [];

    public int? MaxContextLength { get; set; }

    /// <summary>"gguf" eller "mlx".</summary>
    public string? Format { get; set; }

    /// <summary>Ikke sat for embeddings-modeller.</summary>
    public ModelCapabilitiesDto? Capabilities { get; set; }
}
