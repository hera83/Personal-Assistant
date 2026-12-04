namespace web.ViewModels.Documents;

/// <summary>Siden Dokumenter: mappetræet, den valgte mappe og dens indhold.</summary>
public class IndexDocumentsViewModel
{
    public List<FolderTreeItemViewModel> Tree { get; set; } = [];
    public Guid FolderId { get; set; }
    public string FolderName { get; set; } = string.Empty;
    public bool IsRoot { get; set; }
    public Guid? ParentId { get; set; }
    public string Path { get; set; } = string.Empty;
    public List<BreadcrumbViewModel> Breadcrumbs { get; set; } = [];
    public List<FolderRowViewModel> Folders { get; set; } = [];
    public List<FileRowViewModel> Files { get; set; } = [];
    /// <summary>Endelserne til accept på upload-feltet fra api (step 54). Tom, når api ikke gav listen.</summary>
    public string Accept { get; set; } = string.Empty;

    /// <summary>Kort oversigt over det, der kan uploades og laves til Markdown, fx "Word (.docx), Excel (.xlsx) …".</summary>
    public string UploadTypesText { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string? Error { get; set; }
}
