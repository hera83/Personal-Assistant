using System.Globalization;
using System.Text;
using api.Data.Models;
using api.Extensions;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.Realtime;
using api.Managers.Documents.Dtos;
using api.Managers.Documents.Interfaces;
using api.Managers.Embeddings;
using api.Repositories.DocumentChunks.Dtos;
using api.Repositories.DocumentChunks.Interfaces;
using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.DocumentFiles.Interfaces;
using api.Repositories.DocumentFolders;
using api.Repositories.DocumentFolders.Dtos;
using api.Repositories.DocumentFolders.Interfaces;
using api.Repositories.ModelRoles.Interfaces;

namespace api.Managers.Documents;

/// <summary>
/// Brugerens dokumenter: tre rødder (Dokumenthotel, Møder og Projekter) med mapper og filer, papirkurv og versioner.
/// Mapper og filer håndteres af hvert sit repository, og manageren holder dem i takt (fx når en mappe med filer slettes).
/// Visning og søgning står her, mapper i .Folders, filer i .Files, papirkurven i .Trash, versioner i .Versions og stierne,
/// som filværktøjerne bruger, i .Paths. Søgningen er hybrid med rollen Embeddings, når den kan bruges (step 25, managers/Embeddings/EmbeddingQuery).
/// </summary>
public partial class DocumentManager(
    IDocumentFolderRepository folders,
    IDocumentFileRepository files,
    IDocumentChunkRepository chunks,
    IModelRoleRepository modelRoles,
    AiAdapterFactory adapters,
    VoiceActivity voiceActivity,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<DocumentManager> logger) : IDocumentManager
{
    /// <summary>Så meget af en tekstfil vises og kan rettes på siden (tegn).</summary>
    public const int MaxViewChars = 1_000_000;

    /// <summary>Den længste tekst, der kan gemmes i en fil fra editoren, et værktøj eller en konvertering til Markdown (tegn).</summary>
    public const int MaxTextChars = DocumentFileHelper.MaxMarkdownChars;

    /// <summary>Uddraget af et afsnit i søgeresultater.</summary>
    public const int ExcerptChars = 300;

    private static readonly StringComparer NameOrder = StringComparer.Create(CultureInfo.GetCultureInfo("da-DK"), CompareOptions.IgnoreCase);

    public async Task<List<DocumentTreeNodeDto>> GetTreeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var roots = await folders.EnsureRootsAsync(userId, cancellationToken);
        var children = (await folders.GetAllAsync(userId, cancellationToken)).Where(x => x.ParentId is not null).ToLookup(x => x.ParentId!.Value);

        DocumentTreeNodeDto Node(DocumentFolderDto folder) => new()
        {
            Id = folder.Id,
            Name = folder.Name,
            Root = folder.Root,
            IsRoot = folder.IsRoot,
            Children = children[folder.Id].OrderBy(x => x.Name, NameOrder).Select(Node).ToList()
        };

        return roots.Select(Node).ToList();
    }

    public async Task<DocumentFolderViewDto?> GetFolderAsync(Guid userId, Guid? folderId, CancellationToken cancellationToken = default)
    {
        var roots = await folders.EnsureRootsAsync(userId, cancellationToken);
        var folder = folderId is { } id ? await folders.GetByIdAsync(userId, id, cancellationToken) : roots.First(x => x.Root == DocumentRoot.Hotel);
        return folder is null ? null : await FolderViewAsync(userId, folder, cancellationToken);
    }

    public async Task<DocumentFolderViewDto?> GetFolderByPathAsync(Guid userId, string path, CancellationToken cancellationToken = default)
    {
        var folder = await LookUpFolderAsync(userId, path, cancellationToken);
        return folder is null ? null : await FolderViewAsync(userId, folder, cancellationToken);
    }

    public async Task<DocumentFileViewDto?> GetFileAsync(Guid userId, Guid fileId, CancellationToken cancellationToken = default)
    {
        var file = await files.GetByIdAsync(userId, fileId, cancellationToken);
        if (file is null)
        {
            return null;
        }

        // Kun Markdown kan rettes. En fil, der endnu ikke er lavet om (step 54), vises med den tekst, der kan læses.
        var isText = DocumentFileHelper.IsMarkdown(DocumentFileHelper.ExtensionOf(file.Name));
        var text = DocumentFileHelper.CanReadText(file.ContentType) ? await files.ReadTextAsync(userId, fileId, MaxViewChars, cancellationToken) : null;
        var all = await folders.GetAllAsync(userId, cancellationToken);
        var folderPath = (await folders.GetPathsAsync(userId, [file.FolderId], cancellationToken)).GetValueOrDefault(file.FolderId, string.Empty);
        return new DocumentFileViewDto
        {
            File = file,
            FolderPath = folderPath,
            Path = DocumentPath.Combine(folderPath, file.Name),
            Breadcrumbs = Breadcrumbs(all, file.FolderId),
            IsText = isText,
            Text = text?.Text,
            TextTruncated = text?.Truncated ?? false,
            TextExtracted = text?.Extracted ?? false,
            ChunkCount = await chunks.CountForFileAsync(userId, fileId, cancellationToken),
            VersionCount = (await files.GetVersionsAsync(userId, fileId, cancellationToken))?.Count ?? 0,
            Conversion = await files.GetConversionAsync(userId, fileId, cancellationToken)
        };
    }

    public async Task<DocumentResultDto<DocumentTextSegmentDto>> ReadTextAtPathAsync(Guid userId, string path, int offset, int length,
        CancellationToken cancellationToken = default)
    {
        // Læsning ændrer intet, så et navn, der sikkert ligner, bruges også (step 62), og MatchedFrom siger det.
        var found = await LookUpFileAsync(userId, path, allowSimilar: true, cancellationToken);
        if (found.File is not { } file)
        {
            return DocumentResultDto<DocumentTextSegmentDto>.Fail(DocumentOutcome.NotFound, FileNotFound(path, found.Suggestions));
        }

        var text = DocumentFileHelper.CanReadText(file.ContentType) ? await files.ReadTextAsync(userId, file.Id, MaxViewChars, cancellationToken) : null;
        if (text is null)
        {
            return DocumentResultDto<DocumentTextSegmentDto>.Fail(DocumentOutcome.NotText, $"{found.Path} har ingen tekst, der kan læses.");
        }

        var start = Math.Min(Math.Max(0, offset), text.Text.Length);
        return DocumentResultDto<DocumentTextSegmentDto>.Success(new DocumentTextSegmentDto
        {
            File = file,
            Path = found.Path,
            MatchedFrom = found.IsGuess ? path : null,
            Offset = start,
            Text = text.Text.Substring(start, Math.Min(Math.Max(0, length), text.Text.Length - start)),
            TotalChars = text.Text.Length
        }, found.Path);
    }

    public Task<DocumentFileContentDto?> GetDownloadAsync(Guid userId, Guid fileId, CancellationToken cancellationToken = default) =>
        files.GetContentAsync(userId, fileId, cancellationToken);

    public async Task<DocumentResultDto<DocumentExportDto>> ExportAsync(Guid userId, Guid fileId, DocumentExportFormat format,
        CancellationToken cancellationToken = default)
    {
        var file = await files.GetByIdAsync(userId, fileId, cancellationToken);
        if (file is null)
        {
            return DocumentResultDto<DocumentExportDto>.Fail(DocumentOutcome.NotFound, "Filen findes ikke.");
        }

        var (text, outcome, error) = await ExportTextAsync(userId, file, format, cancellationToken);
        if (text is null)
        {
            return DocumentResultDto<DocumentExportDto>.Fail(outcome, error!);
        }

        var title = Path.GetFileNameWithoutExtension(file.Name);
        return DocumentResultDto<DocumentExportDto>.Success(new DocumentExportDto
        {
            FileName = title + DocumentExport.Extension(format),
            ContentType = DocumentExport.ContentType(format),
            Content = DocumentExport.Write(format, text, title)
        });
    }

    public async Task<DocumentResultDto<DocumentDocxDto>> ExportDocxAsync(Guid userId, Guid fileId, CancellationToken cancellationToken = default)
    {
        var result = await ExportAsync(userId, fileId, DocumentExportFormat.Docx, cancellationToken);
        return result.IsSuccess
            ? DocumentResultDto<DocumentDocxDto>.Success(new DocumentDocxDto { FileName = result.Value!.FileName, Content = result.Value.Content })
            : DocumentResultDto<DocumentDocxDto>.Fail(result.Outcome, result.Error!);
    }

    /// <summary>Teksten i et Markdown-dokument, der skal eksporteres, eller hvorfor det ikke kan: NotText for andre filer og TooLarge over MaxViewChars.</summary>
    private async Task<(string? Text, DocumentOutcome Outcome, string? Error)> ExportTextAsync(Guid userId, DocumentFileDto file, DocumentExportFormat format,
        CancellationToken cancellationToken)
    {
        var name = DocumentExport.Name(format);
        if (DocumentFileHelper.ExtensionOf(file.Name) != ".md")
        {
            return (null, DocumentOutcome.NotText, $"Kun Markdown-dokumenter (.md) kan hentes som {name}.");
        }

        var text = await files.ReadTextAsync(userId, file.Id, MaxViewChars, cancellationToken);
        if (text is null || text.Unreadable)
        {
            return (null, DocumentOutcome.NotFound, "Filen findes ikke.");
        }

        return text.Truncated
            ? (null, DocumentOutcome.TooLarge, $"Dokumentet er for langt til at blive lavet om til {name}.")
            : (text.Text, DocumentOutcome.Success, null);
    }

    public Task<DocumentChunkDto?> GetChunkAsync(Guid userId, Guid fileId, int ordinal, CancellationToken cancellationToken = default) =>
        chunks.GetAsync(userId, fileId, ordinal, cancellationToken);

    public async Task<List<DocumentSearchHitDto>> SearchAsync(Guid userId, string query, int take, CancellationToken cancellationToken = default)
    {
        var vector = await EmbeddingQuery.CreateAsync(query, modelRoles, adapters, voiceActivity, configuration, logger, cancellationToken);
        var hits = await chunks.SearchAsync(userId, query, Math.Clamp(take, 1, 50), vector, cancellationToken);
        var paths = await folders.GetPathsAsync(userId, hits.Select(x => x.FolderId).ToList(), cancellationToken);
        return hits.Select(x => new DocumentSearchHitDto
        {
            FileId = x.FileId,
            FileName = x.FileName,
            Path = DocumentPath.Combine(paths.GetValueOrDefault(x.FolderId, string.Empty), x.FileName),
            Ordinal = x.Ordinal,
            Heading = x.Heading,
            Excerpt = x.Content.ToExcerpt(ExcerptChars),
            FileSource = x.FileSource
        }).ToList();
    }

    private async Task<DocumentFolderViewDto> FolderViewAsync(Guid userId, DocumentFolderDto folder, CancellationToken cancellationToken)
    {
        var all = await folders.GetAllAsync(userId, cancellationToken);
        var breadcrumbs = Breadcrumbs(all, folder.Id);
        return new DocumentFolderViewDto
        {
            Folder = folder,
            Path = DocumentPath.Combine(breadcrumbs.Select(x => x.Name)),
            Breadcrumbs = breadcrumbs,
            Folders = all.Where(x => x.ParentId == folder.Id).OrderBy(x => x.Name, NameOrder).ToList(),
            Files = (await files.GetInFolderAsync(userId, folder.Id, cancellationToken)).OrderBy(x => x.Name, NameOrder).ToList()
        };
    }

    /// <summary>Mapperne fra roden ned til mappen.</summary>
    private static List<DocumentBreadcrumbDto> Breadcrumbs(List<DocumentFolderDto> all, Guid folderId)
    {
        var byId = all.ToDictionary(x => x.Id);
        var result = new List<DocumentBreadcrumbDto>();
        for (var current = byId.GetValueOrDefault(folderId); current is not null && result.Count < 100; current = current.ParentId is { } parent ? byId.GetValueOrDefault(parent) : null)
        {
            result.Insert(0, new DocumentBreadcrumbDto { Id = current.Id, Name = current.Name });
        }

        return result;
    }

    private async Task<string> FolderPathAsync(Guid userId, Guid folderId, CancellationToken cancellationToken) =>
        (await folders.GetPathsAsync(userId, [folderId], cancellationToken)).GetValueOrDefault(folderId, string.Empty);

    /// <summary>Er navnet taget af en mappe eller en fil i mappen (uden forskel på store og små bogstaver)? Except er den, der omdøbes.</summary>
    private async Task<bool> NameTakenAsync(Guid userId, Guid folderId, string name, Guid? except, CancellationToken cancellationToken)
    {
        var siblings = (await folders.GetChildrenAsync(userId, folderId, cancellationToken)).Where(x => x.Id != except).Select(x => x.Name)
            .Concat((await files.GetInFolderAsync(userId, folderId, cancellationToken)).Where(x => x.Id != except).Select(x => x.Name));
        return siblings.Any(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase));
    }

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    private static DocumentResultDto<T> NotFound<T>(string what) => DocumentResultDto<T>.Fail(DocumentOutcome.NotFound, $"{what} findes ikke.");

    private static DocumentResultDto<T> NameExists<T>(string name) =>
        DocumentResultDto<T>.Fail(DocumentOutcome.NameExists, $"Der findes allerede en mappe eller fil med navnet \"{name}\" i mappen.");

    private static DocumentResultDto<T> RootLocked<T>() =>
        DocumentResultDto<T>.Fail(DocumentOutcome.RootLocked, "Dokumenthotel, Møder og Projekter kan ikke omdøbes, flyttes eller slettes.");
}
