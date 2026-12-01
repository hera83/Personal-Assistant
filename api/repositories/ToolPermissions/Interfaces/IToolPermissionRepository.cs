using api.Repositories.ToolPermissions.Dtos;

namespace api.Repositories.ToolPermissions.Interfaces;

/// <summary>
/// Tilladelserne til værktøjerne (tools.md regel 8). Brugernes valg filtreres altid på brugeren. Rækker uden bruger er en
/// administrators valg om at slå et værktøj fra for alle.
/// </summary>
public interface IToolPermissionRepository
{
    /// <summary>Brugerens egne valg. Værktøjer, hvor brugeren bruger standarden, har ingen række.</summary>
    Task<List<ToolPermissionDto>> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Gemmer brugerens valg for de nævnte værktøjer. Mode = null fjerner valget, så standarden gælder.</summary>
    Task SetForUserAsync(Guid userId, List<SetToolPermissionDto> permissions, CancellationToken cancellationToken = default);

    /// <summary>Værktøjer, en administrator har slået fra for alle.</summary>
    Task<List<string>> GetDisabledForAllAsync(CancellationToken cancellationToken = default);

    Task SetDisabledForAllAsync(List<SetToolPolicyDto> policies, CancellationToken cancellationToken = default);

    /// <summary>Sletter brugerens valg (managers/UserData/). Returnerer antallet af rækker.</summary>
    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
