namespace api.Dtos.McpServers;

/// <summary>Et værktøj på MCP-serveren med administratorens valg. Beskrivelsen og skemaet kommer fra serveren.</summary>
public class McpToolItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string Description { get; set; } = string.Empty;

    /// <summary>JSON-skemaet for argumenterne, som serveren sendte det.</summary>
    public string InputSchemaJson { get; set; } = string.Empty;

    /// <summary>Serverens egen markering af, at værktøjet kun læser. Kun en hjælp.</summary>
    public bool ReadOnlyHint { get; set; }

    public bool IsEnabled { get; set; }
    public bool IsReadOnly { get; set; }

    /// <summary>false, når værktøjet ikke var med i serverens seneste liste.</summary>
    public bool IsAvailable { get; set; }

    /// <summary>Serveren har ændret beskrivelsen eller skemaet, efter værktøjet blev aktiveret. Det er slået fra, til det aktiveres igen.</summary>
    public bool ChangedByServer { get; set; }

    /// <summary>Navnet i tilladelserne under Funktioner (mcp_&lt;id&gt;).</summary>
    public string ToolName { get; set; } = string.Empty;
}
