using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.AiServers.Dtos;
using api.Repositories.AiServerModels.Dtos;
using api.Repositories.AiServers.Dtos;
using api.Repositories.ModelRoles.Dtos;
using api.Repositories.ModelOperations.Dtos;

namespace api.Managers.AiServers.Interfaces;

public interface IAiServerManager
{
    // Servere
    List<AiServerTypeDto> GetServerTypes();

    Task<List<AiServerSummaryDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<AiServerSummaryDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Find automatisk: prøver alle servertyper på adressen. null, hvis adressen ikke er en gyldig http- eller https-adresse.</summary>
    Task<List<AiServerProbeDto>?> DetectAsync(string baseUrl, string? apiKey, CancellationToken cancellationToken = default);

    Task<SaveAiServerResultDto> CreateAsync(CreateAiServerDto dto, CancellationToken cancellationToken = default);

    Task<SaveAiServerResultDto> UpdateAsync(Guid id, UpdateAiServerDto dto, CancellationToken cancellationToken = default);

    Task<DeleteAiServerResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    // Modeller
    Task<ModelOverviewDto?> GetModelOverviewAsync(Guid serverId, CancellationToken cancellationToken = default);

    Task<List<AiServerModelDto>?> GetEnabledModelsAsync(Guid serverId, CancellationToken cancellationToken = default);

    Task<AiServerModelDto?> GetEnabledModelAsync(Guid modelId, CancellationToken cancellationToken = default);

    Task<EnableModelResultDto> EnableModelAsync(Guid serverId, string modelName, List<string> capabilities, CancellationToken cancellationToken = default);

    Task<AiServerModelDto?> UpdateEnabledModelAsync(Guid modelId, UpdateEnabledModelDto dto, CancellationToken cancellationToken = default);

    Task<DisableModelResult> DisableModelAsync(Guid modelId, CancellationToken cancellationToken = default);

    Task<ModelActionResult> UnloadModelAsync(Guid serverId, string modelName, CancellationToken cancellationToken = default);

    // GPU-profil og modelroller (AiServerManager.Roles.cs)
    Task<GpuProfileDto?> GetGpuProfileAsync(Guid serverId, CancellationToken cancellationToken = default);

    Task<(UpdateGpuProfileOutcome Outcome, GpuProfileDto? Profile)> UpdateGpuProfileAsync(Guid serverId, UpdateGpuProfileDto dto,
        CancellationToken cancellationToken = default);

    Task<RolesOverviewDto> GetRolesOverviewAsync(CancellationToken cancellationToken = default);

    /// <summary>Validerer og gemmer alle roller: evnen til rollen, kontekstvinduet og VRAM-budgettet pr. server.</summary>
    Task<SaveRolesResultDto> SaveRolesAsync(List<SetModelRoleDto> roles, CancellationToken cancellationToken = default);

    /// <summary>Test modeller: et kort kald pr. rolle med svartid, tokens pr. sekund og målt VRAM, som gemmes til kalibrering.</summary>
    Task<List<RoleTestResultDto>> TestRolesAsync(string? role = null, CancellationToken cancellationToken = default);

    // Modeloperationer
    Task<StartOperationResultDto> StartOperationAsync(Guid serverId, StartModelOperationDto dto, CancellationToken cancellationToken = default);

    Task<List<ModelOperationDto>?> GetOperationsAsync(Guid serverId, CancellationToken cancellationToken = default);

    Task<bool> CancelOperationAsync(Guid operationId, CancellationToken cancellationToken = default);

    // Til ModelOperationWorker
    Task<int> FailInterruptedOperationsAsync(CancellationToken cancellationToken = default);

    Task<List<ModelOperationDto>> GetQueuedOperationsAsync(CancellationToken cancellationToken = default);

    Task<List<Guid>> GetCancelRequestedOperationIdsAsync(CancellationToken cancellationToken = default);

    /// <summary>Kører én operation i kø til ende. Kaster ved fejl og annullering, som workeren gemmer med MarkOperation…Async.</summary>
    Task RunOperationAsync(Guid operationId, CancellationToken cancellationToken = default);

    Task MarkOperationFailedAsync(Guid operationId, string error, CancellationToken cancellationToken = default);

    Task MarkOperationCancelledAsync(Guid operationId, CancellationToken cancellationToken = default);
}
