namespace api.Managers.AiServers.Dtos;

/// <summary>En models VRAM ved et kontekstvindue: grundforbruget uden kontekst plus KV-cachen.</summary>
public class ModelVramEstimateDto
{
    public VramSource Source { get; set; }

    /// <summary>VRAM uden kontekst (vægte, projektor og overhead). null, når Source er Unknown.</summary>
    public long? BaseBytes { get; set; }

    /// <summary>KV-cachen ved kontekstvinduet. null, når modellens KV-forbrug er ukendt.</summary>
    public long? KvBytes { get; set; }

    public long? TotalBytes => BaseBytes is null ? null : BaseBytes + (KvBytes ?? 0);
}
