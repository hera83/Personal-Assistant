namespace api.Infrastructure.AiAdapters.Dtos;

/// <summary>Lag med samme KV-form. Et lag gemmer KvHeads × (KeyLength + ValueLength) værdier pr. token.</summary>
public class AiKvLayerGroupDto
{
    public int Layers { get; set; }
    public int KvHeads { get; set; }
    public int KeyLength { get; set; }
    public int ValueLength { get; set; }

    /// <summary>Sliding window i tokens. Lagene gemmer højst så mange tokens. null betyder hele konteksten.</summary>
    public int? Window { get; set; }
}
