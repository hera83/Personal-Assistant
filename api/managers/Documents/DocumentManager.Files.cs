using api.Data.Models;
using api.Extensions;
using api.Managers.Documents.Dtos;
using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.DocumentFolders;

namespace api.Managers.Documents;

/// <summary>
/// Filer: opret tekstfiler, upload, vedhæftninger fra samtalen, ret indholdet (det gamle bliver en version), omdøb eller flyt,
/// og læg i papirkurven. Type og størrelse tjekkes, før der skrives til disken (files.md regel 8), og tekstfiler tjekkes som
/// UTF-8, mens de gemmes.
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
        var extension = DocumentFileHelper.ExtensionOf(name);
        if (!DocumentFileHelper.IsText(extension))
        {
            return NotText<DocumentFileDto>();
        }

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

        await using var stream = TextStream(content);
        var created = await files.CreateAsync(userId, new CreateDocumentFileDto
        {
            FolderId = folderId,
            Name = name,
            OriginalFileName = name,
            ContentType = DocumentFileHelper.ContentType(extension),
            Extension = extension,
            Source = source,
            Content = stream
        }, cancellationToken);
        return DocumentResultDto<DocumentFileDto>.Success(created, DocumentPath.Combine(await FolderPathAsync(userId, folderId, cancellationToken), created.Name));
    }

    public async Task<DocumentResultDto<DocumentFileDto>> UploadFileAsync(Guid userId, Guid folderId, UploadDocumentDto upload, CancellationToken cancellationToken = default)
    {
        var name = Path.GetFileName(upload.FileName.Replace('\\', '/')).Trim();
        if (DocumentNames.Validate(name, isFile: true) is { } error)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidName, error);
        }

        if (await folders.GetByIdAsync(userId, folderId, cancellationToken) is null)
        {
            return NotFound<DocumentFileDto>("Mappen");
        }

        if (await NameTakenAsync(userId, folderId, name, null, cancellationToken))
        {
            return NameExists<DocumentFileDto>(name);
        }

        return await StoreUploadAsync(userId, folderId, name, upload, cancellationToken);
    }

    public async Task<DocumentResultDto<DocumentFileDto>> AttachAsync(Guid userId, UploadDocumentDto upload, CancellationToken cancellationToken = default)
    {
        var name = Path.GetFileName(upload.FileName.Replace('\\', '/')).Trim();
        if (DocumentNames.Validate(name, isFile: true) is { } error)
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
        name = DocumentPath.UniqueName(name, taken, isFile: true);
        return name.Length > DocumentNames.MaxLength
            ? DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidName, $"Navnet må højst være {DocumentNames.MaxLength} tegn.")
            : await StoreUploadAsync(userId, folder.Id, name, upload, cancellationToken);
    }

    public async Task<DocumentResultDto<DocumentFileDto>> UpdateTextAsync(Guid userId, Guid fileId, string content, int? expectedVersion, DocumentSource source,
        CancellationToken cancellationToken = default)
    {
        var file = await files.GetByIdAsync(userId, fileId, cancellationToken);
        if (file is null)
        {
            return NotFound<DocumentFileDto>("Filen");
        }

        var extension = DocumentFileHelper.ExtensionOf(file.Name);
        if (!DocumentFileHelper.IsText(extension))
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

        await using var stream = TextStream(content);
        var updated = await files.UpdateContentAsync(userId, fileId, new UpdateDocumentFileContentDto
        {
            ContentType = DocumentFileHelper.ContentType(extension),
            Extension = extension,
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

        // Filen må beholde sin endelse, også en, der ikke kan uploades (mødelyd, .ogg).
        var oldExtension = DocumentFileHelper.ExtensionOf(file.Name);
        if (DocumentNames.Validate(name, isFile: true, keepExtension: oldExtension) is { } error)
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidName, error);
        }

        // Endelsen må kun skifte mellem tekstfiler (fx .txt til .md), fordi indholdet ellers ikke passer til typen.
        name = name.Trim();
        var newExtension = DocumentFileHelper.ExtensionOf(name);
        if (oldExtension != newExtension && !(DocumentFileHelper.IsText(oldExtension) && DocumentFileHelper.IsText(newExtension)))
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidMove,
                $"Endelsen kan ikke ændres fra {oldExtension} til {newExtension}. Kun tekstfiler (.md, .txt og .csv) kan skifte mellem hinanden.");
        }

        if (await folders.GetByIdAsync(userId, folderId, cancellationToken) is null)
        {
            return NotFound<DocumentFileDto>("Den mappe, der skal flyttes til,");
        }

        if (await NameTakenAsync(userId, folderId, name, id, cancellationToken))
        {
            return NameExists<DocumentFileDto>(name);
        }

        // Samme endelse beholder filens type (også mødelyd, som ikke har en type på listen over endelser, der kan uploades).
        var contentType = newExtension == oldExtension ? file.ContentType : DocumentFileHelper.ContentType(newExtension);
        var updated = await files.UpdateAsync(userId, id, folderId, name, contentType, cancellationToken);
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

    /// <summary>
    /// Tjekker størrelse og filens første bytes og gemmer den. Tekstfiler tjekkes som UTF-8, mens de streames til disken, og er de
    /// ugyldige, sletter repositoriet den halve fil igen (InvalidDataException fra <see cref="Utf8ValidatingStream"/>).
    /// </summary>
    private async Task<DocumentResultDto<DocumentFileDto>> StoreUploadAsync(Guid userId, Guid folderId, string name, UploadDocumentDto upload,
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

        var extension = DocumentFileHelper.ExtensionOf(name);
        var header = new byte[DocumentFileHelper.HeaderLength];
        var read = await upload.Content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        upload.Content.Seek(0, SeekOrigin.Begin);
        if (!DocumentFileHelper.MatchesSignature(extension, header.AsSpan(0, read)))
        {
            return InvalidContent(extension);
        }

        var isText = DocumentFileHelper.IsText(extension);
        await using var content = isText ? new Utf8ValidatingStream(upload.Content) : null;
        try
        {
            var created = await files.CreateAsync(userId, new CreateDocumentFileDto
            {
                FolderId = folderId,
                Name = name,
                OriginalFileName = Path.GetFileName(upload.FileName.Replace('\\', '/')),
                ContentType = DocumentFileHelper.ContentType(extension),
                Extension = extension,
                Source = DocumentSource.Upload,
                Content = content ?? upload.Content
            }, cancellationToken);
            return DocumentResultDto<DocumentFileDto>.Success(created, DocumentPath.Combine(await FolderPathAsync(userId, folderId, cancellationToken), created.Name));
        }
        catch (InvalidDataException)
        {
            return InvalidContent(extension);
        }
    }

    private static DocumentResultDto<DocumentFileDto> InvalidContent(string extension) =>
        DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.InvalidContent, extension switch
        {
            ".pdf" => "Filen er ikke en PDF-fil.",
            ".docx" => "Filen er ikke et Word-dokument (DOCX).",
            _ => "Filen er ikke en tekstfil i UTF-8. Gem den som UTF-8, og prøv igen."
        });

    private static DocumentResultDto<T> NotText<T>() =>
        DocumentResultDto<T>.Fail(DocumentOutcome.NotText, "Kun tekstfiler (.md, .txt og .csv) kan skrives og rettes som tekst.");

    private static DocumentResultDto<T> TooLong<T>() =>
        DocumentResultDto<T>.Fail(DocumentOutcome.TooLarge, "Teksten må højst være 1.000.000 tegn.");
}
