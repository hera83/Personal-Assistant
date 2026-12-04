using api.Repositories.WorkFiles.Dtos;

namespace api.Repositories.WorkFiles.Interfaces;

public interface IWorkFileRepository
{
    /// <summary>Brugerens filer sorteret efter navn.</summary>
    Task<List<WorkFileDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Filen med navnet (uden forskel på store og små bogstaver), eller null.</summary>
    Task<WorkFileDto?> GetByNameAsync(Guid userId, string name, CancellationToken cancellationToken = default);

    Task<WorkFileUsageDto> GetUsageAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Hele teksten i filen (højst 1 MB), eller null, når filen ikke findes (eller filen på disken mangler).</summary>
    Task<string?> ReadTextAsync(Guid userId, string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Opretter filen eller erstatter indholdet af en med samme navn (navnet beholder sin stavemåde fra første gang). Filen skrives først, så rækken,
    /// og til sidst slettes den gamle fil. Fejler databasen, slettes den nye fil igen.
    /// </summary>
    Task<WorkFileDto> SaveAsync(Guid userId, SaveWorkFileDto dto, CancellationToken cancellationToken = default);

    /// <summary>Sletter rækken og filen. false, når filen ikke findes.</summary>
    Task<bool> DeleteAsync(Guid userId, string name, CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Sletter filerne (rækkerne og filerne på disken) hos alle brugere, der ikke er rettet siden tidspunktet (UTC). Giver antallet. Til oprydningsjobbet.</summary>
    Task<int> DeleteNotChangedSinceAsync(DateTime beforeUtc, CancellationToken cancellationToken = default);
}
