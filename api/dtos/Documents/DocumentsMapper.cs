using api.Extensions;
using api.Managers.Documents;
using api.Managers.Documents.Dtos;
using api.Repositories.DocumentChunks.Dtos;
using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.DocumentFolders.Dtos;

namespace api.Dtos.Documents;

public static class DocumentsMapper
{
    /// <summary>Formatet fra adressen (docx, xlsx eller pdf), som RequestDto'en allerede har tjekket.</summary>
    public static DocumentExportFormat ToDocumentExportFormat(this ExportDocumentsRequestDto request) =>
        DocumentExport.TryParse(request.Format, out var format) ? format : DocumentExportFormat.Pdf;

    public static GetTreeDocumentsResponseDto ToGetTreeDocumentsResponseDto(this List<DocumentTreeNodeDto> roots) => new() { Roots = roots.Select(ToTreeItem).ToList() };

    public static GetFolderDocumentsResponseDto ToGetFolderDocumentsResponseDto(this DocumentFolderViewDto view) => new()
    {
        Folder = view.Folder.ToFolderItem(),
        Path = view.Path,
        Breadcrumbs = view.Breadcrumbs.Select(ToBreadcrumbItem).ToList(),
        Folders = view.Folders.Select(ToFolderItem).ToList(),
        Files = view.Files.Select(ToFileItem).ToList()
    };

    public static CreateFolderDocumentsResponseDto ToCreateFolderDocumentsResponseDto(this DocumentResultDto<DocumentFolderDto> result) =>
        new() { Folder = result.Value!.ToFolderItem(), Path = result.Path ?? string.Empty };

    public static UpdateFolderDocumentsResponseDto ToUpdateFolderDocumentsResponseDto(this DocumentResultDto<DocumentFolderDto> result) =>
        new() { Folder = result.Value!.ToFolderItem(), Path = result.Path ?? string.Empty };

    public static RestoreFolderDocumentsResponseDto ToRestoreFolderDocumentsResponseDto(this DocumentResultDto<DocumentFolderDto> result) =>
        new() { Folder = result.Value!.ToFolderItem(), Path = result.Path ?? string.Empty };

    public static CreateFileDocumentsResponseDto ToCreateFileDocumentsResponseDto(this DocumentResultDto<DocumentFileDto> result) =>
        new() { File = result.Value!.ToFileItem(), Path = result.Path ?? string.Empty };

    public static UploadFileDocumentsResponseDto ToUploadFileDocumentsResponseDto(this DocumentResultDto<DocumentFileDto> result) => new()
    {
        File = result.Value!.ToFileItem(),
        Path = result.Path ?? string.Empty,
        ConvertedFrom = result.ConvertedFrom,
        Warnings = result.Warnings.ToList()
    };

    public static AttachDocumentsResponseDto ToAttachDocumentsResponseDto(this DocumentResultDto<DocumentFileDto> result) => new()
    {
        File = result.Value!.ToFileItem(),
        Path = result.Path ?? string.Empty,
        ConvertedFrom = result.ConvertedFrom,
        Warnings = result.Warnings.ToList()
    };

    public static GetUploadTypesDocumentsResponseDto ToGetUploadTypesDocumentsResponseDto() => new()
    {
        Extensions = DocumentFileHelper.UploadExtensions.ToList(),
        MaxUploadBytes = DocumentFileHelper.MaxUploadBytes,
        Description = DocumentFileHelper.UploadTypesText
    };

    public static UpdateFileContentDocumentsResponseDto ToUpdateFileContentDocumentsResponseDto(this DocumentResultDto<DocumentFileDto> result) =>
        new() { File = result.Value!.ToFileItem(), Path = result.Path ?? string.Empty };

    public static UpdateFileDocumentsResponseDto ToUpdateFileDocumentsResponseDto(this DocumentResultDto<DocumentFileDto> result) =>
        new() { File = result.Value!.ToFileItem(), Path = result.Path ?? string.Empty };

    public static RestoreFileDocumentsResponseDto ToRestoreFileDocumentsResponseDto(this DocumentResultDto<DocumentFileDto> result) =>
        new() { File = result.Value!.ToFileItem(), Path = result.Path ?? string.Empty };

    public static RestoreVersionDocumentsResponseDto ToRestoreVersionDocumentsResponseDto(this DocumentResultDto<DocumentFileDto> result) =>
        new() { File = result.Value!.ToFileItem(), Path = result.Path ?? string.Empty };

    public static GetFileDocumentsResponseDto ToGetFileDocumentsResponseDto(this DocumentFileViewDto view) => new()
    {
        File = view.File.ToFileItem(),
        Path = view.Path,
        FolderPath = view.FolderPath,
        Breadcrumbs = view.Breadcrumbs.Select(ToBreadcrumbItem).ToList(),
        IsText = view.IsText,
        Text = view.Text,
        TextTruncated = view.TextTruncated,
        TextExtracted = view.TextExtracted,
        ChunkCount = view.ChunkCount,
        VersionCount = view.VersionCount,
        Conversion = view.Conversion is null ? null : new ConversionItemDto
        {
            ConvertedFrom = view.Conversion.ConvertedFrom,
            OriginalFileName = view.File.OriginalFileName,
            OriginalVersion = view.Conversion.OriginalVersion,
            OriginalVersionId = view.Conversion.OriginalVersionId,
            Warnings = view.Conversion.Warnings.ToList(),
            Error = view.Conversion.Error,
            ConvertedAt = view.Conversion.UpdatedAt
        }
    };

    public static GetTrashDocumentsResponseDto ToGetTrashDocumentsResponseDto(this DocumentTrashDto trash) => new()
    {
        RetentionDays = trash.RetentionDays,
        Items = trash.Items.Select(x => new TrashItemDto
        {
            Id = x.Id,
            IsFolder = x.IsFolder,
            Name = x.Name,
            Path = x.Path,
            SizeBytes = x.SizeBytes,
            DeletedAt = x.DeletedAt,
            ExpiresAt = x.ExpiresAt
        }).ToList()
    };

    public static EmptyTrashDocumentsResponseDto ToEmptyTrashDocumentsResponseDto(this EmptyTrashResultDto result) => new() { Folders = result.Folders, Files = result.Files };

    public static GetVersionsDocumentsResponseDto ToGetVersionsDocumentsResponseDto(this DocumentVersionsDto versions) => new()
    {
        File = versions.File.ToFileItem(),
        Path = versions.Path,
        Versions = versions.Versions.Select(ToVersionItem).ToList()
    };

    public static GetVersionDocumentsResponseDto ToGetVersionDocumentsResponseDto(this DocumentVersionViewDto view) => new()
    {
        Version = view.Version.ToVersionItem(),
        File = view.File.ToFileItem(),
        Path = view.Path,
        IsText = view.IsText,
        Text = view.Text,
        TextTruncated = view.TextTruncated
    };

    public static SearchDocumentsResponseDto ToSearchDocumentsResponseDto(this List<DocumentSearchHitDto> hits) => new()
    {
        Hits = hits.Select(x => new SearchHitItemDto
        {
            FileId = x.FileId,
            FileName = x.FileName,
            Path = x.Path,
            Ordinal = x.Ordinal,
            Heading = x.Heading,
            Excerpt = x.Excerpt
        }).ToList()
    };

    public static GetChunkDocumentsResponseDto ToGetChunkDocumentsResponseDto(this DocumentChunkDto chunk) =>
        new() { FileId = chunk.DocumentFileId, Ordinal = chunk.Ordinal, Heading = chunk.Heading, Content = chunk.Content };

    public static UploadDocumentDto ToUploadDocumentDto(this IFormFile file, Stream content) =>
        new() { Content = content, FileName = file.FileName, Length = file.Length };

    private static TreeItemDto ToTreeItem(DocumentTreeNodeDto node) => new()
    {
        Id = node.Id,
        Name = node.Name,
        Root = node.Root.ToString(),
        IsRoot = node.IsRoot,
        Children = node.Children.Select(ToTreeItem).ToList()
    };

    private static BreadcrumbItemDto ToBreadcrumbItem(DocumentBreadcrumbDto breadcrumb) => new() { Id = breadcrumb.Id, Name = breadcrumb.Name };

    private static FolderItemDto ToFolderItem(this DocumentFolderDto folder) => new()
    {
        Id = folder.Id,
        ParentId = folder.ParentId,
        Name = folder.Name,
        Root = folder.Root.ToString(),
        IsRoot = folder.IsRoot,
        CreatedAt = folder.CreatedAt,
        UpdatedAt = folder.UpdatedAt
    };

    private static FileItemDto ToFileItem(this DocumentFileDto file) => new()
    {
        Id = file.Id,
        FolderId = file.FolderId,
        Name = file.Name,
        ContentType = file.ContentType,
        SizeBytes = file.SizeBytes,
        Source = file.Source.ToString(),
        ContentSource = file.ContentSource.ToString(),
        Version = file.Version,
        ContentUpdatedAt = file.ContentUpdatedAt,
        IndexState = file.IndexState.ToString(),
        CreatedAt = file.CreatedAt
    };

    private static VersionItemDto ToVersionItem(this DocumentFileVersionDto version) => new()
    {
        Id = version.Id,
        Version = version.Version,
        ContentType = version.ContentType,
        SizeBytes = version.SizeBytes,
        ContentSource = version.ContentSource.ToString(),
        ContentUpdatedAt = version.ContentUpdatedAt
    };
}
