using System.Text.Json.Serialization;

namespace api.Services.SearXng.Dtos.Config;

/// <summary>En søgemaskine i SearXNG's /config.</summary>
public sealed class ConfigEngineDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    [JsonPropertyName("categories")]
    public List<string> Categories { get; set; } = [];
}
