using api.Services.Mcp.Dtos.Common;
using api.Services.Mcp.Dtos.Tools;

namespace api.Services.Mcp.Interfaces;

public interface IMcpService
{
    /// <summary>Forbinder, initialiserer og henter alle serverens værktøjer (tools/list) med serverens navn og version.</summary>
    Task<ListToolsResponseDto> ListToolsAsync(McpConnectionDto connection, CancellationToken cancellationToken = default);

    /// <summary>Forbinder, initialiserer og kalder ét værktøj (tools/call). Resultatet er tekst.</summary>
    Task<CallToolResponseDto> CallToolAsync(McpConnectionDto connection, string toolName, IReadOnlyDictionary<string, object?> arguments,
        CancellationToken cancellationToken = default);
}
