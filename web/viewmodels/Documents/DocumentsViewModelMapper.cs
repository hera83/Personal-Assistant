using System.Globalization;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Documents;

namespace web.ViewModels.Documents;

public static class DocumentsViewModelMapper
{
    /// <summary>Det største, der kan uploades (som i api).</summary>
    public const long MaxUploadBytes = 25L * 1024 * 1024;

    /// <summary>Oversigten over det, der kan uploades, når api ikke gav den (step 54).</summary>
    public const string DefaultUploadTypesText = "Word, Excel, PowerPoint, PDF, HTML, RTF, CSV, JSON, XML, Markdown og tekstfiler";

    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    /// <summary>accept på upload-feltet ud fra api'ets liste (step 54). Tom (alle filer), når api ikke gav listen: api tjekker filen alligevel.</summary>
    public static string Accept(DocumentUploadTypesDto? uploadTypes) => string.Join(",", uploadTypes?.Extensions ?? []);

    public static IndexDocumentsViewModel ToIndexDocumentsViewModel(this DocumentFolderDto folder, DocumentTreeDto tree, DocumentUploadTypesDto? uploadTypes,
        string? message, string? error)
    {
        var open = folder.Breadcrumbs.Select(x => x.Id).ToHashSet();
        return new IndexDocumentsViewModel
        {
            Tree = tree.Roots.Select(x => TreeItem(x, folder.Folder.Id, open)).ToList(),
            FolderId = folder.Folder.Id,
            FolderName = folder.Folder.Name,
            IsRoot = folder.Folder.IsRoot,
            ParentId = folder.Folder.ParentId,
            Path = folder.Path,
            Breadcrumbs = folder.Breadcrumbs.Select(x => new BreadcrumbViewModel { Id = x.Id, Name = x.Name }).ToList(),
            Folders = folder.Folders.Select(x => new FolderRowViewModel { Id = x.Id, Name = x.Name, UpdatedText = x.UpdatedAt.ToLocalDisplay() }).ToList(),
            Files = folder.Files.Select(x => new FileRowViewModel
            {
                Id = x.Id,
                Name = x.Name,
                Icon = Icon(KindOf(x.Name)),
                SizeText = x.SizeBytes.ToByteSizeDisplay(),
                UpdatedText = x.ContentUpdatedAt.ToLocalDisplay(),
                SourceText = SourceText(x.Source)
            }).ToList(),
            Accept = Accept(uploadTypes),
            UploadTypesText = string.IsNullOrWhiteSpace(uploadTypes?.Description) ? DefaultUploadTypesText : uploadTypes.Description,
            Message = message,
            Error = error
        };
    }

    public static FileDocumentsViewModel ToFileDocumentsViewModel(this DocumentFileDto file, DocumentChunkDto? chunk, string? message, string? error)
    {
        var kind = KindOf(file.File.Name);
        return new FileDocumentsViewModel
        {
            Id = file.File.Id,
            FolderId = file.File.FolderId,
            Name = file.File.Name,
            Path = file.Path,
            Breadcrumbs = file.Breadcrumbs.Select(x => new BreadcrumbViewModel { Id = x.Id, Name = x.Name }).ToList(),
            Kind = kind,
            KindText = KindText(kind),
            Icon = Icon(kind),
            IsText = file.IsText,
            IsMarkdown = file.File.Name.EndsWith(".md", StringComparison.OrdinalIgnoreCase),
            Text = file.Text,
            TextTruncated = file.TextTruncated,
            TextExtracted = file.TextExtracted,
            SizeText = file.File.SizeBytes.ToByteSizeDisplay(),
            SourceText = SourceText(file.File.Source),
            ContentSourceText = ContentSourceText(file.File.ContentSource),
            Version = file.File.Version,
            VersionCount = file.VersionCount,
            UpdatedText = file.File.ContentUpdatedAt.ToLocalDisplay(),
            IndexText = IndexText(file.File.IndexState),
            Source = chunk is null ? null : new SourceViewModel { Ordinal = chunk.Ordinal, Heading = chunk.Heading, Content = chunk.Content },
            Conversion = file.Conversion?.ToConversionViewModel(),
            Message = message,
            Error = error
        };
    }

    /// <summary>Filsidens linje om, hvad filen er lavet af (step 54).</summary>
    public static ConversionViewModel ToConversionViewModel(this DocumentConversionDto conversion)
    {
        var original = string.IsNullOrWhiteSpace(conversion.OriginalFileName) ? "originalen" : conversion.OriginalFileName;
        return new ConversionViewModel
        {
            OriginalFileName = original,
            FormatText = FormatText(conversion.ConvertedFrom),
            ConvertedText = conversion.ConvertedAt.ToLocalDisplay(),
            OriginalVersionId = conversion.OriginalVersionId,
            OriginalVersion = conversion.OriginalVersion,
            Warnings = conversion.Warnings,
            Error = string.IsNullOrWhiteSpace(conversion.Error) ? null : $"Kunne ikke laves om til Markdown: {conversion.Error}"
        };
    }

    /// <summary>
    /// Beskeden efter en upload eller en vedhæftning (step 54): "Rapport.docx er lavet til Markdown og gemt som Rapport.md." og det, der ikke
    /// kom med. En Markdown-fil er bare "uploadet".
    /// </summary>
    public static string UploadMessage(this DocumentFileResultDto result, string uploadedName)
    {
        var name = Path.GetFileName(uploadedName);
        var message = result.ConvertedFrom is null
            ? $"{result.File.Name} er uploadet."
            : $"{(string.IsNullOrWhiteSpace(name) ? "Filen" : name)} er lavet til Markdown og gemt som {result.File.Name}.";
        return result.Warnings.Count == 0 ? message : $"{message} {string.Join(" ", result.Warnings.Select(EndSentence))}";
    }

    /// <summary>Originalens type på dansk ud fra endelsen, fx ".docx" bliver "Word" og ".py" bliver "PY".</summary>
    public static string FormatText(string? extension) => extension?.ToLowerInvariant() switch
    {
        ".docx" => "Word",
        ".xlsx" => "Excel",
        ".pptx" => "PowerPoint",
        ".pdf" => "PDF",
        ".html" or ".htm" => "HTML",
        ".rtf" => "RTF",
        ".csv" or ".tsv" => "CSV",
        ".json" => "JSON",
        ".xml" => "XML",
        ".txt" => "tekst",
        ".md" or ".markdown" => "Markdown",
        null or "" => "en anden type",
        var other => other.TrimStart('.').ToUpperInvariant()
    };

    private static string EndSentence(string text)
    {
        var trimmed = text.Trim();
        return trimmed.Length == 0 || trimmed[^1] is '.' or '!' or '?' ? trimmed : trimmed + ".";
    }

    public static EditDocumentsViewModel ToEditDocumentsViewModel(this DocumentFileDto file) => new()
    {
        Id = file.File.Id,
        Name = file.File.Name,
        Path = file.Path,
        Kind = KindOf(file.File.Name),
        Content = file.Text ?? string.Empty,
        ExpectedVersion = file.File.Version
    };

    /// <summary>Fylder visningsfelterne igen, når formularen vises igen efter en fejl.</summary>
    public static void Refill(this EditDocumentsViewModel model, DocumentFileDto file)
    {
        model.Name = file.File.Name;
        model.Path = file.Path;
        model.Kind = KindOf(file.File.Name);
    }

    public static NewDocumentsViewModel ToNewDocumentsViewModel(this DocumentFolderDto folder) => new()
    {
        FolderId = folder.Folder.Id,
        FolderPath = folder.Path,
        Name = "Noter.md"
    };

    public static MoveDocumentsViewModel ToMoveDocumentsViewModel(this DocumentFileDto file, DocumentTreeDto tree) => new()
    {
        Id = file.File.Id,
        Kind = "file",
        CurrentPath = file.Path,
        Name = file.File.Name,
        TargetFolderId = file.File.FolderId,
        Folders = FolderOptions(tree, null)
    };

    public static MoveDocumentsViewModel ToMoveDocumentsViewModel(this DocumentFolderDto folder, DocumentTreeDto tree) => new()
    {
        Id = folder.Folder.Id,
        Kind = "folder",
        CurrentPath = folder.Path,
        Name = folder.Folder.Name,
        TargetFolderId = folder.Folder.ParentId ?? Guid.Empty,
        Folders = FolderOptions(tree, folder.Folder.Id)
    };

    /// <summary>Alle mapper med deres sti. En mappe kan ikke flyttes ind i sig selv eller en af sine undermapper.</summary>
    public static List<FolderOptionViewModel> FolderOptions(DocumentTreeDto tree, Guid? moving)
    {
        var options = new List<FolderOptionViewModel>();

        void Add(DocumentTreeItemDto item, string parentPath, bool insideMoving)
        {
            var path = parentPath.Length == 0 ? item.Name : $"{parentPath}/{item.Name}";
            var disabled = insideMoving || item.Id == moving;
            options.Add(new FolderOptionViewModel { Id = item.Id, Path = path, Disabled = disabled });
            foreach (var child in item.Children)
            {
                Add(child, path, disabled);
            }
        }

        foreach (var root in tree.Roots)
        {
            Add(root, string.Empty, false);
        }

        return options;
    }

    public static TrashDocumentsViewModel ToTrashDocumentsViewModel(this DocumentTrashDto trash, string? message, string? error) => new()
    {
        Items = trash.Items.Select(x => new TrashItemViewModel
        {
            Id = x.Id,
            IsFolder = x.IsFolder,
            Name = x.Name,
            Path = x.Path,
            DeletedText = x.DeletedAt.ToLocalDisplay(),
            ExpiresText = x.ExpiresAt is { } expires ? expires.ToLocalTime().ToString("d. MMM yyyy", Danish) : null,
            SizeText = x.SizeBytes is { } size ? size.ToByteSizeDisplay() : null
        }).ToList(),
        RetentionText = trash.RetentionDays == 0
            ? "Papirkurven tømmes ikke automatisk."
            : $"Det, der ligger i papirkurven, slettes for altid efter {trash.RetentionDays} dage.",
        Message = message,
        Error = error
    };

    public static VersionsDocumentsViewModel ToVersionsDocumentsViewModel(this DocumentVersionsDto versions) => new()
    {
        FileId = versions.File.Id,
        Name = versions.File.Name,
        Path = versions.Path,
        CurrentVersion = versions.File.Version,
        CurrentUpdatedText = versions.File.ContentUpdatedAt.ToLocalDisplay(),
        IsText = KindOf(versions.File.Name) is "markdown" or "text" or "csv",
        Versions = versions.Versions.Select(x => new VersionRowViewModel
        {
            Id = x.Id,
            Version = x.Version,
            SavedText = x.ContentUpdatedAt.ToLocalDisplay(),
            SizeText = x.SizeBytes.ToByteSizeDisplay(),
            SourceText = ContentSourceText(x.ContentSource),
            CanRestore = CanRestore(x.ContentType, versions.File.ContentType),
            OriginalText = CanRestore(x.ContentType, versions.File.ContentType) ? null : $"Original ({FormatOfContentType(x.ContentType)})"
        }).ToList()
    };

    public static VersionDocumentsViewModel ToVersionDocumentsViewModel(this DocumentVersionDto version, string? error = null)
    {
        var canRestore = CanRestore(version.Version.ContentType, version.File.ContentType);
        return new VersionDocumentsViewModel
        {
            Id = version.Version.Id,
            FileId = version.File.Id,
            Name = version.File.Name,
            Path = version.Path,
            Version = version.Version.Version,
            SavedText = version.Version.ContentUpdatedAt.ToLocalDisplay(),
            SourceText = ContentSourceText(version.Version.ContentSource),

            // En original i et andet format vises som teksten, der er læst ud af den, ikke som filens type (step 54).
            Kind = canRestore ? KindOf(version.File.Name) : "text",
            IsText = version.IsText,
            Text = version.Text,
            TextTruncated = version.TextTruncated,
            CanRestore = canRestore,
            OriginalFormatText = canRestore ? null : FormatOfContentType(version.Version.ContentType),
            Error = error
        };
    }

    /// <summary>
    /// Kun en version i samme format som filen kan gendannes (som i api, step 54). Mangler en af typerne (et ældre api), tillades det, og
    /// api afgør det.
    /// </summary>
    public static bool CanRestore(string versionContentType, string fileContentType) =>
        string.IsNullOrEmpty(versionContentType) || string.IsNullOrEmpty(fileContentType) ||
        string.Equals(versionContentType, fileContentType, StringComparison.OrdinalIgnoreCase);

    /// <summary>En MIME-type på dansk, fx "application/pdf" bliver "PDF".</summary>
    public static string FormatOfContentType(string contentType)
    {
        var type = contentType.ToLowerInvariant();
        return type switch
        {
            "application/pdf" => "PDF",
            "text/csv" => "CSV",
            "text/plain" => "tekst",
            "text/html" => "HTML",
            "text/markdown" => "Markdown",
            _ when type.Contains("wordprocessingml") => "Word",
            _ when type.Contains("spreadsheetml") => "Excel",
            _ when type.Contains("presentationml") => "PowerPoint",
            _ => "en anden type"
        };
    }

    public static SearchDocumentsViewModel ToSearchDocumentsViewModel(string? query, DocumentSearchDto? result) => new()
    {
        Query = query,
        Searched = result is not null,
        Hits = (result?.Hits ?? []).Select(x => new SearchHitViewModel
        {
            FileId = x.FileId,
            Path = x.Path,
            Heading = x.Heading,
            Excerpt = x.Excerpt,
            Ordinal = x.Ordinal
        }).ToList()
    };

    public static AttachResultDocumentsViewModel ToAttachResultDocumentsViewModel(this DocumentFileResultDto result, string uploadedName) => new()
    {
        Id = result.File.Id,
        Name = result.File.Name,
        Path = result.Path,
        ConvertedFrom = result.ConvertedFrom,
        Warnings = result.Warnings,
        Message = result.ConvertedFrom is null && result.Warnings.Count == 0 ? null : result.UploadMessage(uploadedName)
    };

    public static AttachResultDocumentsViewModel ToAttachResultDocumentsViewModel(string error) => new() { Error = error };

    public static CreateDocumentFolderRequestDto ToCreateDocumentFolderRequestDto(Guid parentId, string name) => new() { ParentId = parentId, Name = name };

    /// <summary>Et navn uden endelse får .md, fordi alle filer i dokumenterne er Markdown (step 54). En anden endelse afviser api med en besked ved feltet.</summary>
    public static CreateDocumentFileRequestDto ToCreateDocumentFileRequestDto(this NewDocumentsViewModel model) =>
        new() { FolderId = model.FolderId, Name = WithMarkdownExtension(model.Name), Content = model.Content.ReplaceLineEndings("\n") };

    public static string WithMarkdownExtension(string name)
    {
        var trimmed = name.Trim();
        return Path.HasExtension(trimmed) ? trimmed : trimmed + ".md";
    }

    public static UpdateDocumentContentRequestDto ToUpdateDocumentContentRequestDto(this EditDocumentsViewModel model) =>
        new() { Content = model.Content.ReplaceLineEndings("\n"), ExpectedVersion = model.ExpectedVersion };

    public static UpdateDocumentFileRequestDto ToUpdateDocumentFileRequestDto(this MoveDocumentsViewModel model) =>
        new() { FolderId = model.TargetFolderId, Name = model.Name.Trim() };

    public static UpdateDocumentFolderRequestDto ToUpdateDocumentFolderRequestDto(this MoveDocumentsViewModel model) =>
        new() { ParentId = model.TargetFolderId, Name = model.Name.Trim() };

    /// <summary>markdown, text, csv, pdf eller docx ud fra endelsen.</summary>
    public static string KindOf(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".md" => "markdown",
        ".csv" => "csv",
        ".pdf" => "pdf",
        ".docx" => "docx",
        ".ogg" => "audio",
        _ => "text"
    };

    public static string KindText(string kind) => kind switch
    {
        "markdown" => "Markdown",
        "csv" => "CSV",
        "pdf" => "PDF",
        "docx" => "Word",
        "audio" => "Lyd",
        _ => "Tekst"
    };

    public static string Icon(string kind) => kind switch
    {
        "csv" => "file-spreadsheet",
        "pdf" or "docx" => "file",
        "audio" => "audio-lines",
        _ => "file-text"
    };

    /// <summary>Hvor filen kommer fra.</summary>
    public static string SourceText(string source) => source switch
    {
        "User" => "Skrevet af dig",
        "Assistant" => "Lavet af assistenten",
        "Upload" => "Uploadet",
        "Mail" => "Fra en mail",
        "Web" => "Fra nettet",
        "Meeting" => "Fra et møde",
        _ => source
    };

    /// <summary>Hvem der skrev indholdet.</summary>
    public static string ContentSourceText(string source) => source switch
    {
        "User" => "Rettet af dig",
        "Assistant" => "Rettet af assistenten",
        "Upload" => "Uploadet",
        "Mail" => "Fra en mail",
        "Web" => "Fra nettet",
        "Meeting" => "Fra et møde",
        _ => source
    };

    public static string IndexText(string state) => state switch
    {
        "Indexed" => "Assistenten kan søge i filen.",
        "Pending" => "Filen bliver gjort søgbar om lidt.",
        "NotSupported" => "Filen har ingen tekst, der kan læses (fx en scannet PDF), så assistenten kan ikke søge i den.",
        _ => "Filen kunne ikke gøres søgbar. Gem den igen for at prøve igen."
    };

    private static FolderTreeItemViewModel TreeItem(DocumentTreeItemDto item, Guid current, HashSet<Guid> open) => new()
    {
        Id = item.Id,
        Name = item.Name,
        IsRoot = item.IsRoot,
        IsCurrent = item.Id == current,
        IsOpen = open.Contains(item.Id),
        Children = item.Children.Select(x => TreeItem(x, current, open)).ToList()
    };
}
