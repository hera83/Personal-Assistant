using System.Text.Json.Serialization;

namespace api.Services.LlamaCpp.Dtos.Models;

public class ModelMetaDto
{
    /// <summary>Kontekstvinduet pr. slot, som modellen er indlæst med.</summary>
    [JsonPropertyName("n_ctx")]
    public int? NCtx { get; set; }

    /// <summary>Modellens maksimale kontekst fra træningen.</summary>
    [JsonPropertyName("n_ctx_train")]
    public int? NCtxTrain { get; set; }

    [JsonPropertyName("n_params")]
    public long? NParams { get; set; }

    /// <summary>Vægtenes størrelse i bytes (filstørrelsen, ikke VRAM med KV-cache).</summary>
    public long? Size { get; set; }

    /// <summary>Kvantiseringen, fx "Q4_K - Medium".</summary>
    public string? Ftype { get; set; }
}
