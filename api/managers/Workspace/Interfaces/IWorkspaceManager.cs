using api.Managers.Workspace.Dtos;
using api.Repositories.WorkFiles.Dtos;

namespace api.Managers.Workspace.Interfaces;

/// <summary>
/// Assistentens arbejdsmappe (step 52): kladder og mellemresultater, som assistenten selv skriver og læser, og som brugeren ikke ser.
/// Alle metoder gælder kun brugerens egne filer (Workspace/Workspace.md).
/// </summary>
public interface IWorkspaceManager
{
    Task<WorkspaceListingDto> ListAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Opretter filen eller erstatter indholdet af en med samme navn. Navnet, grænserne for antal og størrelse og teksten (UTF-8) tjekkes.</summary>
    Task<WorkspaceResultDto<WorkFileDto>> SaveAsync(Guid userId, string name, string content, CancellationToken cancellationToken = default);

    /// <summary>Et stykke af filen: højst length tegn fra offset.</summary>
    Task<WorkspaceResultDto<WorkspaceTextSegmentDto>> ReadAsync(Guid userId, string name, int offset, int length, CancellationToken cancellationToken = default);

    Task<WorkspaceResultDto<bool>> DeleteAsync(Guid userId, string name, CancellationToken cancellationToken = default);

    /// <summary>Sletter filer, der ikke er rettet i Workspace:RetentionHours timer (0 = aldrig), hos alle brugere. Giver antallet. Til WorkspaceCleanupWorker.</summary>
    Task<int> PurgeExpiredAsync(CancellationToken cancellationToken = default);
}
