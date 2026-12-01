using api.Data.Models;
using api.Repositories.ModelOperations.Dtos;

namespace api.Repositories.ModelOperations.Interfaces;

public interface IModelOperationRepository
{
    Task<ModelOperationDto> CreateAsync(CreateModelOperationDto dto, CancellationToken cancellationToken = default);

    Task<ModelOperationDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Serverens seneste operationer, nyeste først.</summary>
    Task<List<ModelOperationDto>> GetForServerAsync(Guid aiServerId, int take, CancellationToken cancellationToken = default);

    /// <summary>Er der en operation i kø eller i gang for modellen på serveren?</summary>
    Task<bool> HasActiveAsync(Guid aiServerId, string modelName, CancellationToken cancellationToken = default);

    /// <summary>Er der en operation i kø eller i gang på serveren?</summary>
    Task<bool> HasActiveForServerAsync(Guid aiServerId, CancellationToken cancellationToken = default);

    /// <summary>Operationer i kø, ældste først.</summary>
    Task<List<ModelOperationDto>> GetQueuedAsync(CancellationToken cancellationToken = default);

    /// <summary>Id'erne på operationer i gang, hvor der er bedt om annullering.</summary>
    Task<List<Guid>> GetCancelRequestedRunningIdsAsync(CancellationToken cancellationToken = default);

    Task<bool> MarkRunningAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> UpdateProgressAsync(Guid id, string? statusText, long? completedBytes, long? totalBytes, CancellationToken cancellationToken = default);

    Task<bool> FinishAsync(Guid id, ModelOperationStatus status, string? error, CancellationToken cancellationToken = default);

    /// <summary>Beder om annullering. En operation i kø annulleres med det samme. false, hvis den ikke findes eller er færdig.</summary>
    Task<bool> RequestCancelAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Operationer, der stod som i gang, da api blev stoppet, markeres som fejlet.</summary>
    Task<int> FailInterruptedAsync(string error, CancellationToken cancellationToken = default);
}
