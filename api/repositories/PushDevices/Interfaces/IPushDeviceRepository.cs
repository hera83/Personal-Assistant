using api.Repositories.PushDevices.Dtos;

namespace api.Repositories.PushDevices.Interfaces;

public interface IPushDeviceRepository
{
    /// <summary>Gemmer abonnementet. En adresse, der findes, får de nye nøgler og navnet og flyttes til brugeren (en enhed, der skifter bruger).</summary>
    Task<PushDeviceDto> RegisterAsync(Guid userId, RegisterPushDeviceDto dto, CancellationToken cancellationToken = default);

    Task<List<PushDeviceDto>> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Brugerens enheder med adresse og nøgler til at sende push.</summary>
    Task<List<PushTargetDto>> GetTargetsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<bool> DeleteByEndpointAsync(Guid userId, string endpoint, CancellationToken cancellationToken = default);

    /// <summary>Jobbet: push-tjenesten siger, at abonnementet er udløbet (404 eller 410).</summary>
    Task<bool> DeleteExpiredAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Gemmer, om det seneste push lykkedes. Fejl tælles, til et push lykkes igen.</summary>
    Task RecordResultAsync(Guid id, bool ok, DateTime at, CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
