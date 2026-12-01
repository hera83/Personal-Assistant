using api.Managers.Tools.Dtos;

namespace api.Managers.Tools.Interfaces;

/// <summary>Værktøjerne og tilladelserne til siden Funktioner (tools.md regel 8).</summary>
public interface IToolManager
{
    Task<List<ToolStateDto>> GetToolsAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Gemmer brugerens valg. Et valg, der er det samme som standarden, gemmes ikke. Ukendte værktøjer gemmer intet.</summary>
    Task<UpdateToolsResultDto> UpdatePermissionsAsync(Guid userId, List<UpdateToolPermissionDto> permissions, CancellationToken cancellationToken = default);

    /// <summary>En administrators valg om at slå værktøjer fra for alle. Ukendte værktøjer gemmer intet.</summary>
    Task<UpdateToolsResultDto> UpdatePolicyAsync(Guid userId, List<UpdateToolPolicyDto> policies, CancellationToken cancellationToken = default);
}
