namespace api.Managers.Tools.Dtos;

/// <summary>Resultatet af at gemme tilladelser: værktøjerne bagefter, eller de navne, der ikke findes.</summary>
public class UpdateToolsResultDto
{
    public List<string> UnknownTools { get; set; } = [];
    public List<ToolStateDto> Tools { get; set; } = [];
}
