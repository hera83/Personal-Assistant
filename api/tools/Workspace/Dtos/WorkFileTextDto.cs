using System.Text.Json.Serialization;

namespace api.Tools.Workspace.Dtos;

/// <summary>Et stykke af en fil i arbejdsmappen. NextOffset er sat, når der er mere at læse.</summary>
public class WorkFileTextDto
{
    public string Name { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public int Offset { get; set; }
    public int TotalChars { get; set; }
    /// <summary>Hedder next_offset i svaret, som funktionens beskrivelse siger, så modellen ved, hvilken værdi der skal bruges som offset.</summary>
    [JsonPropertyName("next_offset")]
    public int? NextOffset { get; set; }
}
