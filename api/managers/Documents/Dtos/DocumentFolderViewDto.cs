using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.DocumentFolders.Dtos;

namespace api.Managers.Documents.Dtos;

/// <summary>En mappe med sti, undermapper og filer (sorteret efter navn).</summary>
public class DocumentFolderViewDto
{
    public DocumentFolderDto Folder { get; set; } = new();
    public string Path { get; set; } = string.Empty;
    public List<DocumentBreadcrumbDto> Breadcrumbs { get; set; } = [];
    public List<DocumentFolderDto> Folders { get; set; } = [];
    public List<DocumentFileDto> Files { get; set; } = [];
}
