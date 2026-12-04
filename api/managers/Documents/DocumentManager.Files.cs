using api.Data.Models;
using api.Extensions;
using api.Managers.Documents.Dtos;
using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.DocumentFolders;

namespace api.Managers.Documents;

/// <summary>
/// Filer: opret Markdown-filer, upload og vedhæftninger fra samtalen (laves til Markdown, step 54), ret indholdet (det gamle bliver en
/// version), omdøb eller flyt, og læg i papirkurven. Størrelse og type tjekkes, og filen laves til Markdown, før noget skrives til disken
/// (files.md regel 8). Originalen gemmes ikke.
/// </summary>
public partial class DocumentManager
{
    public async Task<DocumentResultDto<DocumentFileDto>> CreateTextFileAsync(Guid userId, Guid folderId, string name, string content, DocumentSource source,
        CancellationToken cancellationToken = default)
    {
        if (DocumentNames.Validate(name, isFile: true) is { } error)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidName, error);
        }

        name = name.Trim();
        if (content.Length > MaxTextChars)
        {
            return TooLong<DocumentFileDto>();
        }

        if (await folders.GetByIdAsync(userId, folderId, cancellationToken) is null)
        {
            return NotFound<DocumentFileDto>("Mappen");
        }

        if (await NameTakenAsync(userId, folderId, name, null, cancellationToken))
        {
            return NameExists<DocumentFileDto>(name);
        }

        await using var stream = DocumentFileHelper.MarkdownStream(content);
        var created = await files.CreateAsync(userId, new CreateDocumentFileDto
        {
            FolderId = folderId,
            Name = name,
            OriginalFileName = name,
            ContentType = DocumentFileHelper.MarkdownContentType,
            Extension = DocumentFileHelper.MarkdownExtension,
            Source = source,
            Content = stream
        }, cancellationToken);
        return DocumentResultDto<DocumentFileDto>.Success(created, DocumentPath.Combine(await FolderPathAsync(userId, folderId, cancellationToken), created.Name));
    }

    public async Task<DocumentResultDto<DocumentFileDto>> UploadFileAsync(Guid userId, Guid folderId, UploadDocumentDto upload, CancellationToken cancellationToken = default)
    {
        var original = OriginalName(upload);
        if (UploadNameError(original) is { } error)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidName, error);
        }

        // Filen gemmes som Markdown: "Rapport.docx" bliver "Rapport.md" (step 54).
        var name = DocumentFileHelper.MarkdownName(original);
        if (await folders.GetByIdAsync(userId, folderId, cancellationToken) is null)
        {
            return NotFound<DocumentFileDto>("Mappen");
        }

        if (await NameTakenAsync(userId, folderId, name, null, cancellationToken))
        {
            return NameExists<DocumentFileDto>(name);
        }

        return await StoreUploadAsync(userId, folderId, name, original, upload, cancellationToken);
    }

    public async Task<DocumentResultDto<DocumentFileDto>> AttachAsync(Guid userId, UploadDocumentDto upload, CancellationToken cancellationToken = default)
    {
        var original = OriginalName(upload);
        if (UploadNameError(original) is { } error)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidName, error);
        }

        // Vedhæftninger gemmes i Dokumenthotel/Vedhæftninger, som oprettes første gang. Et navn, der er taget, får et nummer.
        var hotel = (await folders.EnsureRootsAsync(userId, cancellationToken)).First(x => x.Root == DocumentRoot.Hotel);
        var folder = (await folders.GetChildrenAsync(userId, hotel.Id, cancellationToken))
                     .FirstOrDefault(x => string.Equals(x.Name, DocumentRoots.AttachmentsFolderName, StringComparison.OrdinalIgnoreCase))
                     ?? await folders.CreateAsync(userId, hotel.Id, DocumentRoots.AttachmentsFolderName, cancellationToken);
        if (folder is null)
        {
            return NotFound<DocumentFileDto>("Mappen");
        }

        var taken = (await files.GetInFolderAsync(userId, folder.Id, cancellationToken)).Select(x => x.Name)
            .Concat((await folders.GetChildrenAsync(userId, folder.Id, cancellationToken)).Select(x => x.Name));
        var name = DocumentPath.UniqueName(DocumentFileHelper.MarkdownName(original), taken, isFile: true);
        return name.Length > DocumentNames.MaxLength
            ? DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidName, $"Navnet må højst være {DocumentNames.MaxLength} tegn.")
            : await StoreUploadAsync(userId, folder.Id, name, original, upload, cancellationToken);
    }

    public async Task<DocumentResultDto<DocumentFileDto>> UpdateTextAsync(Guid userId, Guid fileId, string content, int? expectedVersion, DocumentSource source,
        CancellationToken cancellationToken = default)
    {
        var file = await files.GetByIdAsync(userId, fileId, cancellationToken);
        if (file is null)
        {
            return NotFound<DocumentFileDto>("Filen");
        }

        // Kun Markdown kan rettes. En fil, der endnu ikke er lavet om (step 54), kan læses, men ikke rettes.
        if (!DocumentFileHelper.IsMarkdown(DocumentFileHelper.ExtensionOf(file.Name)))
        {
            return NotText<DocumentFileDto>();
        }

        if (expectedVersion is { } expected && expected != file.Version)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.VersionConflict,
                $"Filen er ændret, siden den blev åbnet (nu version {file.Version}). Kopiér dine ændringer, og åbn filen igen.");
        }

        if (content.Length > MaxTextChars)
        {
            return TooLong<DocumentFileDto>();
        }

        await using var stream = DocumentFileHelper.MarkdownStream(content);
        var updated = await files.UpdateContentAsync(userId, fileId, new UpdateDocumentFileContentDto
        {
            ContentType = DocumentFileHelper.MarkdownContentType,
            Extension = DocumentFileHelper.MarkdownExtension,
            ContentSource = source,
            Content = stream
        }, cancellationToken);
        return updated is null
            ? NotFound<DocumentFileDto>("Filen")
            : DocumentResultDto<DocumentFileDto>.Success(updated, DocumentPath.Combine(await FolderPathAsync(userId, updated.FolderId, cancellationToken), updated.Name));
    }

    public async Task<DocumentResultDto<DocumentFileDto>> UpdateFileAsync(Guid userId, Guid id, Guid folderId, string name, CancellationToken cancellationToken = default)
    {
        var file = await files.GetByIdAsync(userId, id, cancellationToken);
        if (file is null)
        {
            return NotFound<DocumentFileDto>("Filen");
        }

        // Filen må beholde sin endelse, også en, der ikke er Markdown (mødelyd, .ogg, og filer, der endnu ikke er lavet om, step 54).
        var oldExtension = DocumentFileHelper.ExtensionOf(file.Name);
        if (DocumentNames.Validate(name, isFile: true, keepExtension: oldExtension) is { } error)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidName, error);
        }

        // Endelsen kan aldrig skifte, fordi indholdet ellers ikke passer til typen (step 54: alle dokumenter er .md).
        name = name.Trim();
        var newExtension = DocumentFileHelper.ExtensionOf(name);
        if (oldExtension != newExtension)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidMove,
                $"Endelsen kan ikke ændres fra {(oldExtension.Length == 0 ? "ingen" : oldExtension)} til {(newExtension.Length == 0 ? "ingen" : newExtension)}. Filer i dokumenterne er Markdown (.md).");
        }

        if (await folders.GetByIdAsync(userId, folderId, cancellationToken) is null)
        {
            return NotFound<DocumentFileDto>("Den mappe, der skal flyttes til,");
        }

        if (await NameTakenAsync(userId, folderId, name, id, cancellationToken))
        {
            return NameExists<DocumentFileDto>(name);
        }

        var updated = await files.UpdateAsync(userId, id, folderId, name, file.ContentType, cancellationToken);
        return updated is null
            ? NotFound<DocumentFileDto>("Filen")
            : DocumentResultDto<DocumentFileDto>.Success(updated, DocumentPath.Combine(await FolderPathAsync(userId, folderId, cancellationToken), updated.Name));
    }

    public async Task<DocumentResultDto<bool>> TrashFileAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var file = await files.GetByIdAsync(userId, id, cancellationToken);
        if (file is null)
        {
            return NotFound<bool>("Filen");
        }

        var path = DocumentPath.Combine(await FolderPathAsync(userId, file.FolderId, cancellationToken), file.Name);
        return await files.TrashAsync(userId, id, Now, cancellationToken)
            ? DocumentResultDto<bool>.Success(true, path)
            : NotFound<bool>("Filen");
    }

    /// <summary>Filnavnet uden mapper, som brugerens browser eller mailen gav det.</summary>
    private static string OriginalName(UploadDocumentDto upload) => Path.GetFileName(upload.FileName.Replace('\\', '/')).Trim();

    /// <summary>Fejlen i navnet på en fil, der uploades: selve navnet (tegn og længde) og navnet med .md, eller null.</summary>
    private static string? UploadNameError(string original) =>
        DocumentNames.Validate(original, isFile: false) ?? DocumentNames.Validate(DocumentFileHelper.MarkdownName(original), isFile: true);

    /// <summary>
    /// Tjekker størrelsen, laver filen til Markdown (step 54) og gemmer den som .md. En fil, der ikke kan laves om (typen kan ikke uploades,
    /// de første bytes passer ikke til endelsen, eller filen er tom eller ødelagt), giver InvalidContent med forklaringen og listen over det,
    /// der kan uploades. Originalen gemmes ikke.
    /// </summary>
    private async Task<DocumentResultDto<DocumentFileDto>> StoreUploadAsync(Guid userId, Guid folderId, string name, string original, UploadDocumentDto upload,
        CancellationToken cancellationToken)
    {
        if (upload.Length > DocumentFileHelper.MaxUploadBytes)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.TooLarge, "Filen må højst være 25 MB.");
        }

        if (upload.Length == 0)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidContent, "Filen er tom.");
        }

        MarkdownConversionResult converted;
        try
        {
            converted = DocumentFileHelper.ToMarkdown(upload.Content, original);
        }
        catch (ConversionException ex)
        {
            return CannotConvert(ex.Message);
        }

        var convertedFrom = DocumentFileHelper.ConvertedFrom(original);
        var warnings = converted.Warnings.ToList();
        await using var stream = DocumentFileHelper.MarkdownStream(converted.Markdown);
        var created = await files.CreateAsync(userId, new CreateDocumentFileDto
        {
            FolderId = folderId,
            Name = name,
            OriginalFileName = original,
            ContentType = DocumentFileHelper.MarkdownContentType,
            Extension = DocumentFileHelper.MarkdownExtension,
            Source = DocumentSource.Upload,
            Content = stream,
            ConvertedFrom = convertedFrom,
            ConversionWarnings = warnings
        }, cancellationToken);

        var result = DocumentResultDto<DocumentFileDto>.Success(created, DocumentPath.Combine(await FolderPathAsync(userId, folderId, cancellationToken), created.Name));
        result.ConvertedFrom = convertedFrom;
        result.Warnings = warnings;
        return result;
    }

    /// <summary>Filen kunne ikke laves om til Markdown: forklaringen fra konverteringen og det, der kan uploades.</summary>
    private static DocumentResultDto<DocumentFileDto> CannotConvert(string reason) =>
        DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidContent, $"{reason} Filer, der kan uploades: {DocumentFileHelper.UploadTypesText}.");

    private static DocumentResultDto<T> NotText<T>() =>
        DocumentResultDto<T>.Fail(DocumentOutcome.NotText, "Kun Markdown-filer (.md) kan skrives og rettes som tekst. Filen bliver lavet om til Markdown af sig selv.");

    private static DocumentResultDto<T> TooLong<T>() =>
        DocumentResultDto<T>.Fail(DocumentOutcome.TooLarge, "Teksten må højst være 1.000.000 tegn.");
}
