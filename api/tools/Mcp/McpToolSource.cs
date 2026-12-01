using api.Managers.McpServers.Interfaces;

namespace api.Tools.Mcp;

/// <summary>
/// De aktiverede værktøjer fra eksterne MCP-servere til ToolRegistry. Funktionsnavnene gøres unikke, hvis to servere giver samme navn
/// (fx "Home Assistant" og "Home-Assistant").
/// </summary>
public class McpToolSource(IMcpServerManager manager) : IToolSource
{
    public async Task<IReadOnlyList<ITool>> GetToolsAsync(CancellationToken cancellationToken = default)
    {
        var used = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<ITool>();
        foreach (var tool in await manager.GetEnabledToolsAsync(cancellationToken))
        {
            var name = McpFunctionNames.Create(tool.ServerName, tool.Name);
            for (var number = 2; !used.Add(name); number++)
            {
                var suffix = $"_{number}";
                var baseName = McpFunctionNames.Create(tool.ServerName, tool.Name);
                name = (baseName.Length + suffix.Length > McpFunctionNames.MaxLength ? baseName[..(McpFunctionNames.MaxLength - suffix.Length)] : baseName) + suffix;
            }

            result.Add(new McpTool(tool, name, manager));
        }

        return result;
    }
}
