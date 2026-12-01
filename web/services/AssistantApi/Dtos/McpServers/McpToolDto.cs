namespace web.Services.AssistantApi.Dtos.McpServers;

/// <summary>Et værktøj på en MCP-server med administratorens valg. Beskrivelsen og skemaet kommer fra serveren.</summary>
public class McpToolDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string Description { get; set; } = string.Empty;
    public string InputSchemaJson { get; set; } = string.Empty;
    public bool ReadOnlyHint { get; set; }
    public bool IsEnabled { get; set; }
    public bool IsReadOnly { get; set; }
    public bool IsAvailable { get; set; }
    public bool ChangedByServer { get; set; }

    /// <summary>Navnet under Funktioner (mcp_&lt;id&gt;).</summary>
    public string ToolName { get; set; } = string.Empty;
}
