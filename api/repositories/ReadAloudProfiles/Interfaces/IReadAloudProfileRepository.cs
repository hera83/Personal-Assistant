using api.Repositories.ReadAloudProfiles.Dtos;

namespace api.Repositories.ReadAloudProfiles.Interfaces;

public interface IReadAloudProfileRepository
{
    /// <summary>Brugerens profil for dokumentet, eller null.</summary>
    Task<ReadAloudProfileDto?> GetAsync(Guid userId, Guid documentFileId, CancellationToken cancellationToken = default);

    /// <summary>Opretter eller retter brugerens profil for dokumentet. null, når dokumentet ikke findes for brugeren.</summary>
    Task<ReadAloudProfileDto?> SaveAsync(Guid userId, Guid documentFileId, SaveReadAloudProfileDto dto, CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
