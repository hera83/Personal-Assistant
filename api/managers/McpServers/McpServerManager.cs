using api.Managers.McpServers.Dtos;
using api.Managers.McpServers.Interfaces;
using api.Repositories.McpServers.Dtos;
using api.Repositories.McpServers.Interfaces;
using api.Services.Mcp.Dtos.Common;
using api.Services.Mcp.Interfaces;

namespace api.Managers.McpServers;

/// <summary>
/// Værktøjerne fra eksterne MCP-servere til assistenten: hvilke der må bruges (til tools/Mcp/) og kald med den rigtige forbindelse,
/// som kombinerer repositoriet og services/Mcp/. Test forbindelse og statusjobbet ligger i managers/Connections/.
/// </summary>
public class McpServerManager(IMcpServerRepository servers, IMcpService mcp) : IMcpServerManager
{
    public Task<List<EnabledMcpToolDto>> GetEnabledToolsAsync(CancellationToken cancellationToken = default) =>
        servers.GetEnabledToolsAsync(cancellationToken);

    public async Task<McpToolCallResultDto> CallToolAsync(Guid toolId, IReadOnlyDictionary<string, object?> arguments,
        CancellationToken cancellationToken = default)
    {
        // Værktøjet og serveren tjekkes igen, fordi administratoren kan have slået dem fra, mens svaret kørte.
        var target = await servers.GetCallTargetAsync(toolId, cancellationToken);
        if (target is null)
        {
            return new McpToolCallResultDto { Outcome = McpToolCallOutcome.NotAvailable };
        }

        var connection = new McpConnectionDto
        {
            BaseUrl = target.Connection.BaseUrl,
            ApiKey = target.Connection.ApiKey,
            RequestTimeoutSeconds = target.Connection.RequestTimeoutSeconds
        };
        var response = await mcp.CallToolAsync(connection, target.ToolName, arguments, cancellationToken);
        return new McpToolCallResultDto { Outcome = McpToolCallOutcome.Success, IsError = response.IsError, Text = response.Text };
    }
}
