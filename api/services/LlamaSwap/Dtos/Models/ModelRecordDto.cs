using System.Text.Json;

namespace api.Services.LlamaSwap.Dtos.Models;

/// <summary>
/// En model i /v1/models. Evnerne og kontekstvinduet kommer fra konfigurationen eller fra modellens server, første gang modellen er
/// indlæst, så en model, der aldrig har været indlæst, kan mangle dem.
/// </summary>
public class ModelRecordDto
{
    public string Id { get; set; } = string.Empty;
    public string? OwnedBy { get; set; }
    public ArchitectureDto? Architecture { get; set; }

    /// <summary>Fx {"function_calling": true} eller {"embeddings": true}.</summary>
    public Dictionary<string, JsonElement>? Capabilities { get; set; }

    public int? ContextLength { get; set; }
    public ModelMetaDto? Meta { get; set; }
    public ModelStatusDto? Status { get; set; }
}
