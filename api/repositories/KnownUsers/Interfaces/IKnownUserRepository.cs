using api.Repositories.KnownUsers.Dtos;

namespace api.Repositories.KnownUsers.Interfaces;

public interface IKnownUserRepository
{
    /// <summary>Gemmer, at brugeren er set med rollen.</summary>
    Task RecordAsync(Guid userId, bool isAdmin, DateTime seenAt, CancellationToken cancellationToken = default);

    Task<KnownUserDto?> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Administratorerne, api har set.</summary>
    Task<List<Guid>> GetAdminIdsAsync(CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
