namespace web.Services.AssistantApi.Dtos.McpServers;

/// <summary>Svaret fra McpServers/GetTools og McpServers/UpdateTools.</summary>
public class McpToolsDto
{
    public List<McpToolDto> Tools { get; set; } = [];
}
