using api.Managers.McpServers.Dtos;
using api.Repositories.McpServers.Dtos;

namespace api.Managers.McpServers.Interfaces;

public interface IMcpServerManager
{
    /// <summary>De værktøjer, assistenten må bruge: aktiveret, i serverens seneste liste og på en aktiv server.</summary>
    Task<List<EnabledMcpToolDto>> GetEnabledToolsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Kalder et værktøj med serverens forbindelse. NotAvailable, hvis værktøjet ikke må bruges længere. Fejl fra serveren går videre som
    /// McpException.
    /// </summary>
    Task<McpToolCallResultDto> CallToolAsync(Guid toolId, IReadOnlyDictionary<string, object?> arguments, CancellationToken cancellationToken = default);
}
