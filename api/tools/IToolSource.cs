namespace api.Tools;

/// <summary>
/// Værktøjer, der ikke er skrevet i C#, men bygges ud fra data, fx de aktiverede værktøjer fra eksterne MCP-servere (tools/Mcp/).
/// ToolRegistry henter dem én gang pr. scope.
/// </summary>
public interface IToolSource
{
    Task<IReadOnlyList<ITool>> GetToolsAsync(CancellationToken cancellationToken = default);
}
