namespace api.Dtos.Documents;

/// <summary>En mappe med sti, undermapper og filer.</summary>
public class GetFolderDocumentsResponseDto
{
    public FolderItemDto Folder { get; set; } = new();
    public string Path { get; set; } = string.Empty;
    public List<BreadcrumbItemDto> Breadcrumbs { get; set; } = [];
    public List<FolderItemDto> Folders { get; set; } = [];
    public List<FileItemDto> Files { get; set; } = [];
}
