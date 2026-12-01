using System.Globalization;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Documents;

namespace web.ViewModels.Documents;

public static class DocumentsViewModelMapper
{
    /// <summary>Det største, der kan uploades (som i api).</summary>
    public const long MaxUploadBytes = 25L * 1024 * 1024;

    /// <summary>De filtyper, der kan uploades og vedhæftes.</summary>
    public static readonly string[] Extensions = [".md", ".txt", ".csv", ".pdf", ".docx"];

    public static string Accept => string.Join(",", Extensions);

    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    public static IndexDocumentsViewModel ToIndexDocumentsViewModel(this DocumentFolderDto folder, DocumentTreeDto tree, string? message, string? error)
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
            Accept = Accept,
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
            Message = message,
            Error = error
        };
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
            SourceText = ContentSourceText(x.ContentSource)
        }).ToList()
    };

    public static VersionDocumentsViewModel ToVersionDocumentsViewModel(this DocumentVersionDto version) => new()
    {
        Id = version.Version.Id,
        FileId = version.File.Id,
        Name = version.File.Name,
        Path = version.Path,
        Version = version.Version.Version,
        SavedText = version.Version.ContentUpdatedAt.ToLocalDisplay(),
        SourceText = ContentSourceText(version.Version.ContentSource),
        Kind = KindOf(version.File.Name),
        IsText = version.IsText,
        Text = version.Text,
        TextTruncated = version.TextTruncated
    };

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

    public static AttachResultDocumentsViewModel ToAttachResultDocumentsViewModel(this DocumentFileResultDto result) =>
        new() { Id = result.File.Id, Name = result.File.Name, Path = result.Path };

    public static AttachResultDocumentsViewModel ToAttachResultDocumentsViewModel(string error) => new() { Error = error };

    public static CreateDocumentFolderRequestDto ToCreateDocumentFolderRequestDto(Guid parentId, string name) => new() { ParentId = parentId, Name = name };

    public static CreateDocumentFileRequestDto ToCreateDocumentFileRequestDto(this NewDocumentsViewModel model) =>
        new() { FolderId = model.FolderId, Name = model.Name.Trim(), Content = model.Content.ReplaceLineEndings("\n") };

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
