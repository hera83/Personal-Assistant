using System.Text.Json;

namespace api.Infrastructure.AiAdapters.Dtos;

/// <summary>Et værktøj, modellen må kalde: navn, beskrivelse og JSON-skema for argumenterne (fra AIFunction).</summary>
public class AiToolDefinitionDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public JsonElement ParametersSchema { get; set; }
}
