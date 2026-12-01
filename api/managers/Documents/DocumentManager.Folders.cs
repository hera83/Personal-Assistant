using api.Managers.Documents.Dtos;
using api.Repositories.DocumentFolders.Dtos;

namespace api.Managers.Documents;

/// <summary>Mapper: opret, omdøb eller flyt, og læg i papirkurven sammen med alt i dem.</summary>
public partial class DocumentManager
{
    public async Task<DocumentResultDto<DocumentFolderDto>> CreateFolderAsync(Guid userId, Guid parentId, string name, CancellationToken cancellationToken = default)
    {
        if (DocumentNames.Validate(name, isFile: false) is { } error)
        {
            return DocumentResultDto<DocumentFolderDto>.Fail(DocumentOutcome.InvalidName, error);
        }

        name = name.Trim();
        if (await folders.GetByIdAsync(userId, parentId, cancellationToken) is null)
        {
            return NotFound<DocumentFolderDto>("Mappen");
        }

        if (await NameTakenAsync(userId, parentId, name, null, cancellationToken))
        {
            return NameExists<DocumentFolderDto>(name);
        }

        var created = await folders.CreateAsync(userId, parentId, name, cancellationToken);
        return created is null
            ? NotFound<DocumentFolderDto>("Mappen")
            : DocumentResultDto<DocumentFolderDto>.Success(created, await FolderPathAsync(userId, created.Id, cancellationToken));
    }

    public async Task<DocumentResultDto<DocumentFolderDto>> UpdateFolderAsync(Guid userId, Guid id, Guid parentId, string name, CancellationToken cancellationToken = default)
    {
        var folder = await folders.GetByIdAsync(userId, id, cancellationToken);
        if (folder is null)
        {
            return NotFound<DocumentFolderDto>("Mappen");
        }

        if (folder.IsRoot)
        {
            return RootLocked<DocumentFolderDto>();
        }

        if (DocumentNames.Validate(name, isFile: false) is { } error)
        {
            return DocumentResultDto<DocumentFolderDto>.Fail(DocumentOutcome.InvalidName, error);
        }

        name = name.Trim();
        if (await folders.GetByIdAsync(userId, parentId, cancellationToken) is null)
        {
            return NotFound<DocumentFolderDto>("Den mappe, der skal flyttes til,");
        }

        if ((await folders.GetSubtreeIdsAsync(userId, id, cancellationToken)).Contains(parentId))
        {
            return DocumentResultDto<DocumentFolderDto>.Fail(DocumentOutcome.InvalidMove, "En mappe kan ikke flyttes ind i sig selv eller en af sine undermapper.");
        }

        if (await NameTakenAsync(userId, parentId, name, id, cancellationToken))
        {
            return NameExists<DocumentFolderDto>(name);
        }

        var updated = await folders.UpdateAsync(userId, id, parentId, name, cancellationToken);
        return updated is null
            ? NotFound<DocumentFolderDto>("Mappen")
            : DocumentResultDto<DocumentFolderDto>.Success(updated, await FolderPathAsync(userId, updated.Id, cancellationToken));
    }

    public async Task<DocumentResultDto<bool>> TrashFolderAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var folder = await folders.GetByIdAsync(userId, id, cancellationToken);
        if (folder is null)
        {
            return NotFound<bool>("Mappen");
        }

        if (folder.IsRoot)
        {
            return RootLocked<bool>();
        }

        // Stien gemmes, før mappen ryger i papirkurven. Filerne i hele undertræet følger med (TrashedWithId = mappen).
        var path = await FolderPathAsync(userId, id, cancellationToken);
        var now = Now;
        var trashed = await folders.TrashAsync(userId, id, now, cancellationToken);
        if (trashed.Count == 0)
        {
            return NotFound<bool>("Mappen");
        }

        await files.TrashInFoldersAsync(userId, trashed, id, now, cancellationToken);
        return DocumentResultDto<bool>.Success(true, path);
    }
}
