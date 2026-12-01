namespace api.Services.Mcp.Dtos.Tools;

/// <summary>Serverens navn og version fra initialiseringen og alle dens værktøjer.</summary>
public sealed class ListToolsResponseDto
{
    public string? ServerName { get; set; }
    public string? Version { get; set; }
    public List<ToolDto> Tools { get; set; } = [];
}
