using System.Text.Json.Serialization;

namespace api.Services.SearXng.Dtos.Config;

/// <summary>Svaret fra GET /config: instansens version og søgemaskiner. Kun de felter, appen bruger.</summary>
public sealed class ConfigResponseDto
{
    [JsonPropertyName("version")]
    public string? Version { get; set; }

    [JsonPropertyName("instance_name")]
    public string? InstanceName { get; set; }

    [JsonPropertyName("engines")]
    public List<ConfigEngineDto> Engines { get; set; } = [];
}
