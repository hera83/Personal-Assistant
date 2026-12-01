namespace api.Managers.McpServers.Dtos;

/// <summary>Resultatet af et kald af et værktøj på en MCP-server.</summary>
public class McpToolCallResultDto
{
    public McpToolCallOutcome Outcome { get; set; }

    /// <summary>Værktøjet meldte selv en fejl (isError). Text er så fejlbeskeden.</summary>
    public bool IsError { get; set; }

    public string Text { get; set; } = string.Empty;
}
