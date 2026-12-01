namespace web.Services.AssistantApi.Dtos.Documents;

/// <summary>En mappe efter en ændring og dens sti.</summary>
public class DocumentFolderResultDto
{
    public DocumentFolderItemDto Folder { get; set; } = new();
    public string Path { get; set; } = string.Empty;
}
