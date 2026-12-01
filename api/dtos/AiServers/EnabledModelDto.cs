namespace api.Dtos.AiServers;

/// <summary>En model, der er aktiveret i appen.</summary>
public class EnabledModelDto
{
    public Guid Id { get; set; }
    public Guid AiServerId { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Evnerne: completion, tools, vision, audio, speech, thinking, embedding.</summary>
    public List<string> Capabilities { get; set; } = [];

    public bool CapabilitiesSetManually { get; set; }
    public long? SizeBytes { get; set; }
    public string? ParameterSize { get; set; }
    public string? Quantization { get; set; }
    public int? ContextLength { get; set; }
    /// <summary>VRAM uden kontekst, skrevet ind i hånden.</summary>
    public long? ManualVramBytes { get; set; }

    /// <summary>KV-cache pr. token, skrevet ind i hånden, når metadata mangler.</summary>
    public long? ManualKvBytesPerToken { get; set; }

    /// <summary>Serveren har oplyst KV-cachens opbygning, så kontekstvinduet kan beregnes.</summary>
    public bool HasKvLayout { get; set; }

    /// <summary>Senest målte VRAM (Test modeller) og kontekstvinduet, den blev målt ved.</summary>
    public long? MeasuredVramBytes { get; set; }

    public int? MeasuredContextLength { get; set; }
    public DateTime? MeasuredAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
