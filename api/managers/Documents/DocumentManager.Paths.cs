using api.Data.Models;
using api.Extensions;
using api.Managers.Documents.Dtos;
using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.DocumentFolders;
using api.Repositories.DocumentFolders.Dtos;

namespace api.Managers.Documents;

/// <summary>
/// Handlinger ud fra stier som "Dokumenthotel/Projekter/Kundeportal/POC.md" til filværktøjerne. Mapper, der mangler, når en mappe
/// eller fil oprettes, oprettes også (som mkdir -p). Ved flytning skal målmappen findes, så en stavefejl ikke laver nye mapper.
/// </summary>
public partial class DocumentManager
{
    private const string RootError = "Stien skal starte med Dokumenthotel, Møder eller Projekter, fx Dokumenthotel/Noter/Møde.md.";

    public async Task<DocumentResultDto<DocumentFolderDto>> CreateFolderAtPathAsync(Guid userId, string path, CancellationToken cancellationToken = default)
    {
        var names = DocumentPath.Split(path);
        if (names.Count < 2)
        {
            return DocumentResultDto<DocumentFolderDto>.Fail(DocumentOutcome.InvalidName, "Skriv stien til den nye mappe, fx Dokumenthotel/Projekter/Kundeportal.");
        }

        if (await folders.ResolvePathAsync(userId, path, cancellationToken) is { } existing)
        {
            return DocumentResultDto<DocumentFolderDto>.Fail(DocumentOutcome.NameExists, $"Mappen {await FolderPathAsync(userId, existing.Id, cancellationToken)} findes allerede.");
        }

        return await EnsureFolderPathAsync(userId, names, cancellationToken);
    }

    public async Task<DocumentResultDto<DocumentFileDto>> CreateFileAtPathAsync(Guid userId, string path, string content, DocumentSource source,
        CancellationToken cancellationToken = default)
    {
        var names = DocumentPath.Split(path);
        if (names.Count < 2)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidName, "Skriv stien til filen, fx Dokumenthotel/Noter/Møde.md.");
        }

        // Navnet tjekkes først, så en fil med en anden endelse end .md (step 54) ikke efterlader nye, tomme mapper.
        if (DocumentNames.Validate(names[^1], isFile: true) is { } error)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidName, error);
        }

        var folder = await EnsureFolderPathAsync(userId, names.Take(names.Count - 1).ToList(), cancellationToken);
        return folder.IsSuccess
            ? await CreateTextFileAsync(userId, folder.Value!.Id, names[^1], content, source, cancellationToken)
            : DocumentResultDto<DocumentFileDto>.Fail(folder.Outcome, folder.Error!);
    }

    public async Task<DocumentResultDto<DocumentFileDto>> EditFileAtPathAsync(Guid userId, string path, string? content, string? find, string? replace, DocumentSource source,
        CancellationToken cancellationToken = default)
    {
        var found = await ResolveFileAsync(userId, path, cancellationToken);
        if (found is null)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.NotFound, $"Filen {path} findes ikke.");
        }

        var file = found.Value.File;
        if (content is not null)
        {
            return await UpdateTextAsync(userId, file.Id, content, file.Version, source, cancellationToken);
        }

        if (string.IsNullOrEmpty(find))
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidContent, "Giv enten content med hele det nye indhold eller find og replace.");
        }

        if (!DocumentFileHelper.IsMarkdown(DocumentFileHelper.ExtensionOf(file.Name)))
        {
            return NotText<DocumentFileDto>();
        }

        var text = await files.ReadTextAsync(userId, file.Id, MaxTextChars, cancellationToken);
        if (text is null)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.NotFound, $"Filen {path} findes ikke.");
        }

        if (text.Truncated)
        {
            return TooLong<DocumentFileDto>();
        }

        var first = text.Text.IndexOf(find, StringComparison.Ordinal);
        if (first < 0)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.TextNotFound,
                "Teksten i find findes ikke i filen. Læs filen, og prøv igen med teksten, præcis som den står.");
        }

        if (text.Text.IndexOf(find, first + find.Length, StringComparison.Ordinal) >= 0)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.TextNotFound,
                "Teksten i find findes flere steder i filen. Tag mere tekst med, så den kun findes ét sted.");
        }

        var updated = text.Text[..first] + (replace ?? string.Empty) + text.Text[(first + find.Length)..];
        return await UpdateTextAsync(userId, file.Id, updated, file.Version, source, cancellationToken);
    }

    public async Task<DocumentResultDto<DocumentFileDto>> MoveFileAtPathAsync(Guid userId, string path, string newPath, CancellationToken cancellationToken = default)
    {
        var found = await ResolveFileAsync(userId, path, cancellationToken);
        if (found is null)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.NotFound, $"Filen {path} findes ikke.");
        }

        var target = await TargetFolderAsync(userId, newPath, cancellationToken);
        return target.Folder is null
            ? DocumentResultDto<DocumentFileDto>.Fail(target.Outcome, target.Error!)
            : await UpdateFileAsync(userId, found.Value.File.Id, target.Folder.Id, target.Name, cancellationToken);
    }

    public async Task<DocumentResultDto<DocumentFolderDto>> MoveFolderAtPathAsync(Guid userId, string path, string newPath, CancellationToken cancellationToken = default)
    {
        var folder = await folders.ResolvePathAsync(userId, path, cancellationToken);
        if (folder is null)
        {
            return DocumentResultDto<DocumentFolderDto>.Fail(DocumentOutcome.NotFound, $"Mappen {path} findes ikke.");
        }

        var target = await TargetFolderAsync(userId, newPath, cancellationToken);
        return target.Folder is null
            ? DocumentResultDto<DocumentFolderDto>.Fail(target.Outcome, target.Error!)
            : await UpdateFolderAsync(userId, folder.Id, target.Folder.Id, target.Name, cancellationToken);
    }

    public async Task<DocumentResultDto<bool>> TrashFileAtPathAsync(Guid userId, string path, CancellationToken cancellationToken = default)
    {
        var found = await ResolveFileAsync(userId, path, cancellationToken);
        return found is null
            ? DocumentResultDto<bool>.Fail(DocumentOutcome.NotFound, $"Filen {path} findes ikke.")
            : await TrashFileAsync(userId, found.Value.File.Id, cancellationToken);
    }

    public async Task<DocumentResultDto<bool>> TrashFolderAtPathAsync(Guid userId, string path, CancellationToken cancellationToken = default)
    {
        var folder = await folders.ResolvePathAsync(userId, path, cancellationToken);
        return folder is null
            ? DocumentResultDto<bool>.Fail(DocumentOutcome.NotFound, $"Mappen {path} findes ikke.")
            : await TrashFolderAsync(userId, folder.Id, cancellationToken);
    }

    public async Task<DocumentResultDto<DocumentExportTargetDto>> GetExportTargetAtPathAsync(Guid userId, string path, DocumentExportFormat format,
        CancellationToken cancellationToken = default)
    {
        var found = await ResolveFileAsync(userId, path, cancellationToken);
        if (found is null)
        {
            return DocumentResultDto<DocumentExportTargetDto>.Fail(DocumentOutcome.NotFound, $"Filen {path} findes ikke.");
        }

        var (file, filePath) = found.Value;
        var (text, outcome, error) = await ExportTextAsync(userId, file, format, cancellationToken);
        return text is null
            ? DocumentResultDto<DocumentExportTargetDto>.Fail(outcome, outcome == DocumentOutcome.NotFound ? $"Filen {path} findes ikke." : error!)
            : DocumentResultDto<DocumentExportTargetDto>.Success(new DocumentExportTargetDto
            {
                FileId = file.Id,
                FileName = Path.GetFileNameWithoutExtension(file.Name) + DocumentExport.Extension(format),
                Format = format
            }, filePath);
    }

    /// <summary>Filen og dens sti, når stien peger på en fil.</summary>
    private async Task<(DocumentFileDto File, string Path)?> ResolveFileAsync(Guid userId, string path, CancellationToken cancellationToken)
    {
        var names = DocumentPath.Split(path);
        if (names.Count < 2)
        {
            return null;
        }

        var folder = await folders.ResolvePathAsync(userId, DocumentPath.Combine(names.Take(names.Count - 1)), cancellationToken);
        var file = folder is null
            ? null
            : (await files.GetInFolderAsync(userId, folder.Id, cancellationToken)).FirstOrDefault(x => string.Equals(x.Name, names[^1], StringComparison.OrdinalIgnoreCase));
        return file is null ? null : (file, DocumentPath.Combine(await FolderPathAsync(userId, folder!.Id, cancellationToken), file.Name));
    }

    /// <summary>Mappen, der skal flyttes til, og det nye navn ud fra den sidste del af stien.</summary>
    private async Task<(DocumentFolderDto? Folder, string Name, DocumentOutcome Outcome, string? Error)> TargetFolderAsync(Guid userId, string newPath,
        CancellationToken cancellationToken)
    {
        var names = DocumentPath.Split(newPath);
        if (names.Count < 2)
        {
            return (null, string.Empty, DocumentOutcome.InvalidName, "Skriv den nye sti med mappen og navnet, fx Dokumenthotel/Arkiv/Møde.md.");
        }

        var parentPath = DocumentPath.Combine(names.Take(names.Count - 1));
        var parent = await folders.ResolvePathAsync(userId, parentPath, cancellationToken);
        return parent is null
            ? (null, names[^1], DocumentOutcome.NotFound, $"Mappen {parentPath} findes ikke. Opret den først.")
            : (parent, names[^1], DocumentOutcome.Success, null);
    }

    /// <summary>Finder mapperne i stien og opretter dem, der mangler.</summary>
    private async Task<DocumentResultDto<DocumentFolderDto>> EnsureFolderPathAsync(Guid userId, IReadOnlyList<string> names, CancellationToken cancellationToken)
    {
        if (names.Count == 0 || !DocumentRoots.TryParse(names[0], out var root))
        {
            return DocumentResultDto<DocumentFolderDto>.Fail(DocumentOutcome.InvalidName, RootError);
        }

        var current = (await folders.EnsureRootsAsync(userId, cancellationToken)).First(x => x.Root == root);
        foreach (var name in names.Skip(1))
        {
            var existing = (await folders.GetChildrenAsync(userId, current.Id, cancellationToken))
                .FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                current = existing;
                continue;
            }

            var created = await CreateFolderAsync(userId, current.Id, name, cancellationToken);
            if (!created.IsSuccess)
            {
                return created;
            }

            current = created.Value!;
        }

        return DocumentResultDto<DocumentFolderDto>.Success(current, await FolderPathAsync(userId, current.Id, cancellationToken));
    }
}
