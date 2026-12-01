namespace web.Services.AssistantApi.Dtos.Documents;

/// <summary>En mappe med sti, undermapper og filer.</summary>
public class DocumentFolderDto
{
    public DocumentFolderItemDto Folder { get; set; } = new();
    public string Path { get; set; } = string.Empty;
    public List<DocumentBreadcrumbDto> Breadcrumbs { get; set; } = [];
    public List<DocumentFolderItemDto> Folders { get; set; } = [];
    public List<DocumentFileItemDto> Files { get; set; } = [];
}
