using api.Repositories.DocumentFolders.Dtos;

namespace api.Repositories.DocumentFolders.Interfaces;

/// <summary>Mapperne i brugernes dokumenter, stierne og mappernes del af papirkurven (Documents/DocumentFolders.md).</summary>
public interface IDocumentFolderRepository
{
    Task<List<DocumentFolderDto>> EnsureRootsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<DocumentFolderDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<DocumentFolderDto?> GetInTrashAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<List<DocumentFolderDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<List<DocumentFolderDto>> GetChildrenAsync(Guid userId, Guid parentId, CancellationToken cancellationToken = default);

    Task<DocumentFolderDto?> ResolvePathAsync(Guid userId, string path, CancellationToken cancellationToken = default);

    Task<Dictionary<Guid, string>> GetPathsAsync(Guid userId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    Task<DocumentFolderDto?> CreateAsync(Guid userId, Guid parentId, string name, CancellationToken cancellationToken = default);

    Task<DocumentFolderDto?> UpdateAsync(Guid userId, Guid id, Guid parentId, string name, CancellationToken cancellationToken = default);

    Task<List<Guid>> GetSubtreeIdsAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<List<Guid>> TrashAsync(Guid userId, Guid id, DateTime deletedAt, CancellationToken cancellationToken = default);

    Task<DocumentFolderDto?> RestoreAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<List<DocumentFolderDto>> GetTrashAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<List<DocumentFolderDto>> GetExpiredTrashAsync(DateTime deletedBefore, int take, CancellationToken cancellationToken = default);

    Task<int> PurgeAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
