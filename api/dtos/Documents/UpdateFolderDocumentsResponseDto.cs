namespace api.Dtos.Documents;

public class UpdateFolderDocumentsResponseDto
{
    public FolderItemDto Folder { get; set; } = new();
    public string Path { get; set; } = string.Empty;
}
