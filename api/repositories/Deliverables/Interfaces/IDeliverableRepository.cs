using api.Data.Models;
using api.Repositories.Deliverables.Dtos;

namespace api.Repositories.Deliverables.Interfaces;

/// <summary>Leverancerne (step 16): projektplaner og POC-specifikationer i kø og færdige. Bruger-ejet: metoder med userId filtrerer på den.</summary>
public interface IDeliverableRepository
{
    Task<DeliverableDto> CreateAsync(Guid userId, CreateDeliverableDto dto, CancellationToken cancellationToken = default);

    Task<DeliverableDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Brugerens leverancer, nyeste først, evt. kun et mødes.</summary>
    Task<List<DeliverableDto>> GetAllAsync(Guid userId, Guid? meetingId, CancellationToken cancellationToken = default);

    /// <summary>Leverancerne fra projektets møder og samtaler, nyeste først (step 18).</summary>
    Task<List<DeliverableDto>> GetForProjectAsync(Guid userId, Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>Den ældste leverance i kø på tværs af brugere (baggrundsjobbet).</summary>
    Task<QueuedDeliverableDto?> GetNextQueuedAsync(CancellationToken cancellationToken = default);

    Task<bool> SetStatusAsync(Guid userId, Guid id, DeliverableStatus status, string? error, CancellationToken cancellationToken = default);

    /// <summary>Leverancen er gemt som filen (med det navn, den fik).</summary>
    Task<bool> CompleteAsync(Guid userId, Guid id, Guid fileId, string fileName, string model, DateTime completedAt, CancellationToken cancellationToken = default);

    /// <summary>Ved opstart: leverancer, der var ved at blive lavet, da api stoppede, kommer i kø igen. Returnerer antallet.</summary>
    Task<int> ResetGeneratingAsync(CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
