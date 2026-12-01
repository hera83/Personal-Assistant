using api.Repositories.Avatars.Dtos;

namespace api.Repositories.Avatars.Interfaces;

public interface IAvatarRepository
{
    Task<AvatarDto?> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Filen til visning, eller null, når brugeren ikke har et billede (eller filen mangler).</summary>
    Task<AvatarFileDto?> GetFileAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Gemmer billedet og erstatter et tidligere: filen skrives først, så rækken, og til sidst slettes den gamle fil.</summary>
    Task<AvatarDto> SaveAsync(Guid userId, SaveAvatarDto dto, CancellationToken cancellationToken = default);

    /// <summary>Sletter rækken og filen. false, når brugeren ikke har et billede.</summary>
    Task<bool> DeleteAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
