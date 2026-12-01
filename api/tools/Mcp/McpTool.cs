using System.Text.Json;
using api.Managers.McpServers.Interfaces;
using api.Repositories.McpServers.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.Mcp;

/// <summary>
/// Ét værktøj fra en ekstern MCP-server, som administratoren har aktiveret. Hvert værktøj har sin egen tilladelse under navnet mcp_&lt;id&gt;,
/// som ikke ændres, når serveren eller værktøjet får et nyt navn. Værktøjet ændrer noget, medmindre administratoren har markeret det som
/// kun læsning, og svaret er altid indhold udefra (tools.md regel 1 og 11).
/// </summary>
public sealed class McpTool(EnabledMcpToolDto tool, string functionName, IMcpServerManager manager) : ITool
{
    private IReadOnlyList<AIFunction>? _functions;

    public string Name => NameFor(tool.ToolId);

    public string DisplayName => string.IsNullOrWhiteSpace(tool.Title) ? tool.Name : tool.Title;

    public string Description => string.IsNullOrWhiteSpace(tool.Description) ? $"Værktøjet {tool.Name} på MCP-serveren {tool.ServerName}." : tool.Description;

    public ToolEffect Effect => tool.IsReadOnly ? ToolEffect.Read : ToolEffect.Change;

    public bool ReturnsExternalContent => true;

    public string? Source => tool.ServerName;

    public IReadOnlyList<AIFunction> Functions => _functions ??= [new McpFunction(tool, functionName, manager)];

    public string? DescribeCall(string function, JsonElement arguments) => $"Kør {DisplayName} på {tool.ServerName}";

    /// <summary>Navnet i tilladelserne og adgangsloggen for værktøjet med det id. Ændres aldrig.</summary>
    public static string NameFor(Guid toolId) => $"mcp_{toolId:N}";
}
