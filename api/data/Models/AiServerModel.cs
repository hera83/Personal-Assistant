namespace api.Data.Models;

/// <summary>En model på en AI-server, som administratoren har aktiveret i appen. Findes rækken, er modellen aktiveret.</summary>
public class AiServerModel : EntityBase
{
    public Guid AiServerId { get; set; }
    public AiServer? AiServer { get; set; }

    /// <summary>Modellens navn på serveren, fx "gemma4:12b-it-qat".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Evnerne kommasepareret, fx "completion,tools,vision" (AiModelCapabilities).</summary>
    public string Capabilities { get; set; } = string.Empty;

    /// <summary>Evnerne er sat i hånden, fordi serveren ikke kan oplyse dem.</summary>
    public bool CapabilitiesSetManually { get; set; }

    public long? SizeBytes { get; set; }
    public string? ParameterSize { get; set; }
    public string? Quantization { get; set; }
    public int? ContextLength { get; set; }

    /// <summary>VRAM uden kontekst (vægte og overhead), angivet i hånden, når serveren ikke kan oplyse det.</summary>
    public long? ManualVramBytes { get; set; }

    /// <summary>KV-cache pr. token i bytes, angivet i hånden, når modellens metadata mangler.</summary>
    public long? ManualKvBytesPerToken { get; set; }

    /// <summary>KV-cachens opbygning fra modellens metadata som JSON (AiKvLayoutDto). null, hvis serveren ikke oplyser den.</summary>
    public string? KvLayoutJson { get; set; }

    /// <summary>Senest målte VRAM (fx fra Ollamas /api/ps) og kontekstvinduet, modellen var indlæst med. Kalibrerer beregningen.</summary>
    public long? MeasuredVramBytes { get; set; }

    public int? MeasuredContextLength { get; set; }
    public DateTime? MeasuredAt { get; set; }
}
