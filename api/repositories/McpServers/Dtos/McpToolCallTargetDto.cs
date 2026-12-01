namespace api.Repositories.McpServers.Dtos;

/// <summary>Det, der skal til for at kalde et værktøj: serverens dekrypterede forbindelse og værktøjets navn på serveren.</summary>
public class McpToolCallTargetDto
{
    public McpServerConnectionDto Connection { get; set; } = new();
    public string ToolName { get; set; } = string.Empty;
}
