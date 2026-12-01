using api.Repositories.ModelRoles.Dtos;

namespace api.Repositories.ModelRoles.Interfaces;

public interface IModelRoleRepository
{
    Task<List<ModelRoleDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Rollevalget for én rolle (AiModelRoles) med serverens dekrypterede forbindelse, eller null, hvis rollen ikke er sat.</summary>
    Task<ModelRoleSelectionDto?> GetSelectionAsync(string role, CancellationToken cancellationToken = default);

    /// <summary>Gemmer alle roller på én gang. Roller, der ikke er med, fjernes.</summary>
    Task<List<ModelRoleDto>> SaveAllAsync(List<SetModelRoleDto> roles, CancellationToken cancellationToken = default);

    /// <summary>Bruges modellen i en rolle? Så kan den ikke deaktiveres.</summary>
    Task<bool> IsModelInUseAsync(Guid aiServerModelId, CancellationToken cancellationToken = default);

    /// <summary>Bruges en model på serveren i en rolle? Så kan serveren ikke slettes.</summary>
    Task<bool> IsServerInUseAsync(Guid aiServerId, CancellationToken cancellationToken = default);
}
