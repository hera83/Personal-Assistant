using api.Infrastructure.AiAdapters;

namespace api.Data.Models;

/// <summary>En AI-server, som en administrator har tilmeldt (connections.md og aiservers.md).</summary>
public class AiServer : EntityBase
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Adapterens servertype, fx "Ollama" eller "OpenAiCompatible" (AiServerTypes).</summary>
    public string ServerType { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>API-nøglen krypteret med Connections:EncryptionKey. Null, hvis serveren ikke kræver nøgle.</summary>
    public string? EncryptedApiKey { get; set; }

    public int RequestTimeoutSeconds { get; set; } = 120;
    public bool IsActive { get; set; } = true;

    /// <summary>Må appen hente, opdatere og slette modeller på serveren? Slået fra som standard.</summary>
    public bool AllowModelManagement { get; set; }

    public ConnectionStatus LastStatus { get; set; } = ConnectionStatus.Unknown;
    public string? LastStatusMessage { get; set; }
    public DateTime? LastCheckedAt { get; set; }
    public string? Version { get; set; }

    /// <summary>
    /// Det, serveren kan ifølge seneste vellykkede Test forbindelse, når det afhænger af versionen eller opstarten (aiservers.md regel 21).
    /// null: ikke tjekket, eller serveren kan alt, servertypen kan. Nulstilles, når servertypen eller adressen ændres.
    /// </summary>
    public AiServerCapabilities? DetectedCapabilities { get; set; }

    // GPU-profil (aiservers.md, Kontekstvindue og VRAM). Skrives ind i hånden.

    /// <summary>VRAM, som andre opgaver bruger på GPU'erne (fx på en delt GPU).</summary>
    public long ReservedVramBytes { get; set; }

    /// <summary>Serverens KV-cache-type: f16, q8_0 eller q4_0 (Ollama: OLLAMA_KV_CACHE_TYPE).</summary>
    public string KvCacheType { get; set; } = "f16";

    /// <summary>Antal samtidige forespørgsler pr. model (Ollama: OLLAMA_NUM_PARALLEL). KV-cachen ganges med det.</summary>
    public int ParallelRequests { get; set; } = 1;

    /// <summary>Sikkerhedsmargen i procent af den VRAM, der er til rådighed.</summary>
    public int SafetyMarginPercent { get; set; } = 10;

    public List<AiServerGpu> Gpus { get; set; } = [];
    public List<AiServerModel> Models { get; set; } = [];
    public List<ModelOperation> Operations { get; set; } = [];
}
