using System.Text.Json;

namespace api.Infrastructure.AiAdapters.Dtos;

/// <summary>Et kald, modellen vil have udført. Arguments er et JSON-objekt.</summary>
public class AiToolCallDto
{
    /// <summary>Kaldets id fra serveren, så resultatet kan knyttes til kaldet. Adapteren laver et, hvis serveren ikke sender et.</summary>
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public JsonElement Arguments { get; set; }
}
