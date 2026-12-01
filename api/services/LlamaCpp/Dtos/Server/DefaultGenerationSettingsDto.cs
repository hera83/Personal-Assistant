using System.Text.Json.Serialization;

namespace api.Services.LlamaCpp.Dtos.Server;

public class DefaultGenerationSettingsDto
{
    /// <summary>Kontekstvinduet pr. slot, som modellen er indlæst med. 0 i routertilstand.</summary>
    [JsonPropertyName("n_ctx")]
    public int? NCtx { get; set; }
}
