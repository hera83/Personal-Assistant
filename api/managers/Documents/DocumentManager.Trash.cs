using api.Data.Models;
using api.Managers.Documents.Dtos;
using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.DocumentFolders;
using api.Repositories.DocumentFolders.Dtos;

namespace api.Managers.Documents;

/// <summary>
/// Papirkurven: gendan, slet for altid, tøm og den automatiske oprydning efter Documents:TrashRetentionDays (0 = aldrig).
/// Rækkefølgen holder mapper og filer i takt uden en transaktion på tværs af repositories (managers.md regel 8): ved gendannelse
/// kommer filerne tilbage før mappen, og ved sletning for altid forsvinder filerne før mappen. Går noget galt midt i, kan
/// handlingen bare gentages.
/// </summary>
public partial class DocumentManager
{
    public const int DefaultTrashRetentionDays = 30;

    /// <summary>Så mange mapper og filer slettes højst pr. gennemløb af oprydningen.</summary>
    private const int ExpiredBatchSize = 200;

    private int RetentionDays =>
        int.TryParse(configuration["Documents:TrashRetentionDays"], out var days) && days >= 0 ? days : DefaultTrashRetentionDays;

    public async Task<DocumentTrashDto> GetTrashAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var trashedFolders = await folders.GetTrashAsync(userId, cancellationToken);
        var trashedFiles = await files.GetTrashAsync(userId, cancellationToken);
        var paths = await folders.GetPathsAsync(userId,
            trashedFolders.Where(x => x.ParentId is not null).Select(x => x.ParentId!.Value).Concat(trashedFiles.Select(x => x.FolderId)).ToList(), cancellationToken);
        var days = RetentionDays;
        DateTime? Expires(DateTime deletedAt) => days == 0 ? null : deletedAt.AddDays(days);

        var items = trashedFolders.Select(x => new DocumentTrashItemDto
            {
                Id = x.Id,
                IsFolder = true,
                Name = x.Name,
                Path = x.ParentId is { } parent ? paths.GetValueOrDefault(parent, string.Empty) : string.Empty,
                DeletedAt = x.DeletedAt!.Value,
                ExpiresAt = Expires(x.DeletedAt!.Value)
            })
            .Concat(trashedFiles.Select(x => new DocumentTrashItemDto
            {
                Id = x.Id,
                IsFolder = false,
                Name = x.Name,
                Path = paths.GetValueOrDefault(x.FolderId, string.Empty),
                SizeBytes = x.SizeBytes,
                DeletedAt = x.DeletedAt!.Value,
                ExpiresAt = Expires(x.DeletedAt!.Value)
            }))
            .OrderByDescending(x => x.DeletedAt)
            .ToList();
        return new DocumentTrashDto { Items = items, RetentionDays = days };
    }

    public async Task<DocumentResultDto<DocumentFolderDto>> RestoreFolderAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        if (await folders.GetInTrashAsync(userId, id, cancellationToken) is null)
        {
            return NotFound<DocumentFolderDto>("Mappen i papirkurven");
        }

        await files.RestoreTrashedWithAsync(userId, id, cancellationToken);
        var restored = await folders.RestoreAsync(userId, id, cancellationToken);
        return restored is null
            ? NotFound<DocumentFolderDto>("Mappen i papirkurven")
            : DocumentResultDto<DocumentFolderDto>.Success(restored, await FolderPathAsync(userId, restored.Id, cancellationToken));
    }

    public async Task<DocumentResultDto<DocumentFileDto>> RestoreFileAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var file = await files.GetInTrashAsync(userId, id, cancellationToken);
        if (file is null)
        {
            return NotFound<DocumentFileDto>("Filen i papirkurven");
        }

        // Ligger mappen ikke længere, hvor den lå (fx i papirkurven selv), kommer filen tilbage i Dokumenthotel.
        var folder = await folders.GetByIdAsync(userId, file.FolderId, cancellationToken)
                     ?? (await folders.EnsureRootsAsync(userId, cancellationToken)).First(x => x.Root == DocumentRoot.Hotel);
        var restored = await files.RestoreAsync(userId, id, folder.Id, cancellationToken);
        return restored is null
            ? NotFound<DocumentFileDto>("Filen i papirkurven")
            : DocumentResultDto<DocumentFileDto>.Success(restored, DocumentPath.Combine(await FolderPathAsync(userId, folder.Id, cancellationToken), restored.Name));
    }

    public async Task<bool> PurgeFolderAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        await folders.GetInTrashAsync(userId, id, cancellationToken) is not null && await PurgeFolderTreeAsync(userId, id, cancellationToken);

    public async Task<bool> PurgeFileAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        await files.GetInTrashAsync(userId, id, cancellationToken) is not null && await files.PurgeAsync(userId, [id], cancellationToken) > 0;

    public async Task<EmptyTrashResultDto> EmptyTrashAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var result = new EmptyTrashResultDto();
        foreach (var folder in await folders.GetTrashAsync(userId, cancellationToken))
        {
            result.Folders += await PurgeFolderTreeAsync(userId, folder.Id, cancellationToken) ? 1 : 0;
        }

        var trashedFiles = (await files.GetTrashAsync(userId, cancellationToken)).Select(x => x.Id).ToList();
        result.Files = trashedFiles.Count == 0 ? 0 : await files.PurgeAsync(userId, trashedFiles, cancellationToken);
        return result;
    }

    public async Task<EmptyTrashResultDto> PurgeExpiredTrashAsync(CancellationToken cancellationToken = default)
    {
        var result = new EmptyTrashResultDto();
        var days = RetentionDays;
        if (days == 0)
        {
            return result;
        }

        var before = Now.AddDays(-days);
        foreach (var folder in await folders.GetExpiredTrashAsync(before, ExpiredBatchSize, cancellationToken))
        {
            result.Folders += await PurgeFolderTreeAsync(folder.UserId, folder.Id, cancellationToken) ? 1 : 0;
        }

        foreach (var user in (await files.GetExpiredTrashAsync(before, ExpiredBatchSize, cancellationToken)).GroupBy(x => x.UserId))
        {
            result.Files += await files.PurgeAsync(user.Key, user.Select(x => x.Id).ToList(), cancellationToken);
        }

        if (result.Folders + result.Files > 0)
        {
            logger.LogInformation("Deleted {Folders} folders and {Files} files from the document trash after {Days} days", result.Folders, result.Files, days);
        }

        return result;
    }

    /// <summary>Sletter alle filer i mappen og dens undermapper for altid (også dem, der lå i papirkurven hver for sig) og derefter mapperne.</summary>
    private async Task<bool> PurgeFolderTreeAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        var subtree = await folders.GetSubtreeIdsAsync(userId, id, cancellationToken);
        await files.PurgeInFoldersAsync(userId, subtree, cancellationToken);
        return await folders.PurgeAsync(userId, id, cancellationToken) > 0;
    }
}
