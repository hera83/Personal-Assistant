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
/// Step 62: en fil eller mappe findes også ud fra den samme sti uden forskel på mellemrum, bindestreger, tegn og endelse (DocumentLookup), og
/// en fil, der ikke findes, giver en fejl med de navne, der ligner. Kun eksporten bruger et navn, der ligner (se DocumentManager.Overview).
/// </summary>
public partial class DocumentManager
{
    private const string RootError = "Stien skal starte med Dokumenthotel, Møder eller Projekter, fx Dokumenthotel/Noter/Møde.md.";

    public async Task<DocumentResultDto<DocumentFolderDto>> CreateFolderAtPathAsync(Guid userId, string path, CancellationToken cancellationToken = default)
    {
        // Step 63: roden og mapperne rettes, når stien er næsten rigtig, og beskeden siger det.
        var fix = DocumentPathFixer.Fix(path, isFile: false);
        if (fix.Names.Count < 2)
        {
            return DocumentResultDto<DocumentFolderDto>.Fail(DocumentOutcome.InvalidName, "Skriv stien til den nye mappe, fx Dokumenthotel/Projekter/Kundeportal.");
        }

        if (FolderNameError(fix.Names.Skip(1)) is { } folderError)
        {
            return DocumentResultDto<DocumentFolderDto>.Fail(DocumentOutcome.InvalidName, folderError);
        }

        var (existing, _) = await FindFolderPathAsync(userId, fix.Names, cancellationToken);
        if (existing is not null)
        {
            return DocumentResultDto<DocumentFolderDto>.Fail(DocumentOutcome.NameExists, $"Mappen {await FolderPathAsync(userId, existing.Id, cancellationToken)} findes allerede.");
        }

        var folder = await EnsureFolderPathAsync(userId, fix.Names, fix.Changes, cancellationToken);
        folder.PathNote = folder.IsSuccess ? DocumentPathFixer.Describe(path, folder.Path!, fix.Changes) : null;
        return folder;
    }

    public async Task<DocumentResultDto<DocumentFileDto>> CreateFileAtPathAsync(Guid userId, string path, string content, DocumentSource source,
        CancellationToken cancellationToken = default)
    {
        // Step 63: roden, mapperne og endelsen rettes, når stien er næsten rigtig, og beskeden siger det.
        var fix = DocumentPathFixer.Fix(path, isFile: true);
        if (fix.Names.Count < 2)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidName, "Skriv stien til filen, fx Dokumenthotel/Noter/Møde.md.");
        }

        // Navnet tjekkes først, så en fil med en endelse, der ikke kan blive .md (step 54), ikke efterlader nye, tomme mapper.
        // Mappernes navne tjekkes også før, så en sti med fx »..« ikke efterlader de mapper, der kom før.
        var names = fix.Names;
        if (DocumentNames.Validate(names[^1], isFile: true) is { } error)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidName, error);
        }

        if (FolderNameError(names.Skip(1).Take(names.Count - 2)) is { } folderError)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidName, folderError);
        }

        var folder = await EnsureFolderPathAsync(userId, names.Take(names.Count - 1).ToList(), fix.Changes, cancellationToken);
        if (!folder.IsSuccess)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(folder.Outcome, folder.Error!);
        }

        // En fil med samme navn, også skrevet lidt anderledes (»Indkøbs liste« for »Indkøbsliste.md«), overskrives aldrig: modellen skal rette den.
        var key = DocumentNameMatcher.Compact(names[^1]);
        var existing = (await files.GetInFolderAsync(userId, folder.Value!.Id, cancellationToken))
            .FirstOrDefault(x => DocumentFileHelper.IsMarkdown(DocumentFileHelper.ExtensionOf(x.Name)) && DocumentNameMatcher.Compact(x.Name) == key);
        if (key.Length > 0 && existing is not null)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.NameExists,
                $"Filen {DocumentPath.Combine(folder.Path!, existing.Name)} findes allerede. Læs den, og ret den med edit_file, eller giv den nye fil et andet navn.");
        }

        var file = await CreateTextFileAsync(userId, folder.Value!.Id, names[^1], content, source, cancellationToken);
        file.PathNote = file.IsSuccess ? DocumentPathFixer.Describe(path, file.Path ?? DocumentPath.Combine(folder.Path!, names[^1]), fix.Changes) : null;
        return file;
    }

    /// <summary>Den sti, en ny fil eller mappe får (step 63), uden at oprette noget: til bekræftelseskortet.</summary>
    public async Task<string> PreviewNewPathAsync(Guid userId, string path, bool isFile, CancellationToken cancellationToken = default)
    {
        var fix = DocumentPathFixer.Fix(path, isFile);
        if (fix.Names.Count < 2)
        {
            return path;
        }

        var folderNames = isFile ? fix.Names.Take(fix.Names.Count - 1).ToList() : fix.Names;
        var (_, existingNames) = await FindFolderPathAsync(userId, folderNames, cancellationToken);
        var names = existingNames.Concat(folderNames.Skip(existingNames.Count)).ToList();
        if (isFile)
        {
            names.Add(fix.Names[^1]);
        }

        return DocumentPath.Combine(names);
    }

    public async Task<DocumentResultDto<DocumentFileDto>> EditFileAtPathAsync(Guid userId, string path, string? content, string? find, string? replace, DocumentSource source,
        CancellationToken cancellationToken = default)
    {
        var found = await LookUpFileAsync(userId, path, allowSimilar: false, cancellationToken);
        if (found.File is not { } file)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.NotFound, FileNotFound(path, found.Suggestions));
        }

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
        var found = await LookUpFileAsync(userId, path, allowSimilar: false, cancellationToken);
        if (found.File is not { } file)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.NotFound, FileNotFound(path, found.Suggestions));
        }

        var target = await TargetFolderAsync(userId, newPath, cancellationToken);
        return target.Folder is null
            ? DocumentResultDto<DocumentFileDto>.Fail(target.Outcome, target.Error!)
            : await UpdateFileAsync(userId, file.Id, target.Folder.Id, target.Name, cancellationToken);
    }

    public async Task<DocumentResultDto<DocumentFolderDto>> MoveFolderAtPathAsync(Guid userId, string path, string newPath, CancellationToken cancellationToken = default)
    {
        var folder = await LookUpFolderAsync(userId, path, cancellationToken);
        if (folder is null)
        {
            return DocumentResultDto<DocumentFolderDto>.Fail(DocumentOutcome.NotFound, FolderNotFound(path));
        }

        var target = await TargetFolderAsync(userId, newPath, cancellationToken);
        return target.Folder is null
            ? DocumentResultDto<DocumentFolderDto>.Fail(target.Outcome, target.Error!)
            : await UpdateFolderAsync(userId, folder.Id, target.Folder.Id, target.Name, cancellationToken);
    }

    public async Task<DocumentResultDto<bool>> TrashFileAtPathAsync(Guid userId, string path, CancellationToken cancellationToken = default)
    {
        var found = await LookUpFileAsync(userId, path, allowSimilar: false, cancellationToken);
        return found.File is not { } file
            ? DocumentResultDto<bool>.Fail(DocumentOutcome.NotFound, FileNotFound(path, found.Suggestions))
            : await TrashFileAsync(userId, file.Id, cancellationToken);
    }

    public async Task<DocumentResultDto<bool>> TrashFolderAtPathAsync(Guid userId, string path, CancellationToken cancellationToken = default)
    {
        var folder = await LookUpFolderAsync(userId, path, cancellationToken);
        return folder is null
            ? DocumentResultDto<bool>.Fail(DocumentOutcome.NotFound, FolderNotFound(path))
            : await TrashFolderAsync(userId, folder.Id, cancellationToken);
    }

    public async Task<DocumentResultDto<DocumentExportTargetDto>> GetExportTargetAtPathAsync(Guid userId, string path, DocumentExportFormat format,
        CancellationToken cancellationToken = default)
    {
        // Eksporten ændrer intet, så et navn, der sikkert ligner, bruges også (step 62). Stien i resultatet er den rigtige.
        var found = await LookUpFileAsync(userId, path, allowSimilar: true, cancellationToken);
        if (found.File is not { } file)
        {
            return DocumentResultDto<DocumentExportTargetDto>.Fail(DocumentOutcome.NotFound, FileNotFound(path, found.Suggestions));
        }

        var filePath = found.Path;
        var (text, outcome, error) = await ExportTextAsync(userId, file, format, cancellationToken);
        return text is null
            ? DocumentResultDto<DocumentExportTargetDto>.Fail(outcome, outcome == DocumentOutcome.NotFound ? FileNotFound(path, []) : error!)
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

    /// <summary>Mappen ud fra stien: den præcise sti, ellers den samme sti uden forskel på store og små bogstaver, mellemrum, bindestreger og tegn (step 62).</summary>
    private async Task<DocumentFolderDto?> LookUpFolderAsync(Guid userId, string path, CancellationToken cancellationToken)
    {
        if (await folders.ResolvePathAsync(userId, path, cancellationToken) is { } folder)
        {
            return folder;
        }

        return DocumentLookup.ResolveFolder(await DocumentLookup.LoadAsync(userId, folders, files, cancellationToken), path) is { } match
            ? await folders.GetByIdAsync(userId, match.Id, cancellationToken)
            : null;
    }

    private static string FolderNotFound(string path) => $"Mappen {path} findes ikke. Se alle mapper og dokumenter med list_folder uden sti.";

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

    /// <summary>
    /// Finder mapperne i stien og opretter dem, der mangler. En mappe, der findes med samme navn uden forskel på store og små bogstaver,
    /// mellemrum, bindestreger og tegn (step 63), bruges i stedet for en ny, og det skrives i changes.
    /// </summary>
    private async Task<DocumentResultDto<DocumentFolderDto>> EnsureFolderPathAsync(Guid userId, IReadOnlyList<string> names, List<string> changes,
        CancellationToken cancellationToken)
    {
        if (names.Count == 0 || !DocumentRoots.TryParse(names[0], out var root))
        {
            return DocumentResultDto<DocumentFolderDto>.Fail(DocumentOutcome.InvalidName, RootError);
        }

        var current = (await folders.EnsureRootsAsync(userId, cancellationToken)).First(x => x.Root == root);
        foreach (var name in names.Skip(1))
        {
            var existing = SameFolder(await folders.GetChildrenAsync(userId, current.Id, cancellationToken), name);
            if (existing is not null)
            {
                if (!string.Equals(existing.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    changes.Add($"mappen {name} findes som {existing.Name}");
                }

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

    /// <summary>
    /// Mapperne i stien, så langt de findes (samme regel som EnsureFolderPathAsync), uden at oprette noget: den sidste mappe, når hele stien
    /// findes, og navnene, som de hedder, på dem, der findes.
    /// </summary>
    private async Task<(DocumentFolderDto? Folder, List<string> Names)> FindFolderPathAsync(Guid userId, IReadOnlyList<string> names,
        CancellationToken cancellationToken)
    {
        if (names.Count == 0 || !DocumentRoots.TryParse(names[0], out var root))
        {
            return (null, []);
        }

        var current = (await folders.EnsureRootsAsync(userId, cancellationToken)).First(x => x.Root == root);
        List<string> found = [current.Name];
        foreach (var name in names.Skip(1))
        {
            var existing = SameFolder(await folders.GetChildrenAsync(userId, current.Id, cancellationToken), name);
            if (existing is null)
            {
                return (null, found);
            }

            found.Add(existing.Name);
            current = existing;
        }

        return (current, found);
    }

    private static string? FolderNameError(IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            if (DocumentNames.Validate(name, isFile: false) is { } error)
            {
                return $"Mappen »{name}« i stien kan ikke bruges: {error}";
            }
        }

        return null;
    }

    /// <summary>Mappen med navnet uden forskel på store og små bogstaver, ellers den eneste med samme bogstaver og tal (»Kunde portal« = »Kundeportal«).</summary>
    private static DocumentFolderDto? SameFolder(IReadOnlyList<DocumentFolderDto> children, string name)
    {
        var exact = children.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
        {
            return exact;
        }

        var key = DocumentNameMatcher.Key(name);
        var same = children.Where(x => DocumentNameMatcher.Key(x.Name) == key).ToList();
        return key.Length > 0 && same.Count == 1 ? same[0] : null;
    }
}
