namespace api.Services.Mcp.Dtos.Tools;

/// <summary>Et værktøj, som serveren beskriver det i tools/list.</summary>
public sealed class ToolDto
{
    public string Name { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string Description { get; set; } = string.Empty;

    /// <summary>JSON-skemaet for argumenterne som rå JSON.</summary>
    public string InputSchemaJson { get; set; } = "{\"type\":\"object\"}";

    /// <summary>Serverens markering (annotations.readOnlyHint). Ikke til at stole på, kun en hjælp til administratoren.</summary>
    public bool ReadOnlyHint { get; set; }
}
