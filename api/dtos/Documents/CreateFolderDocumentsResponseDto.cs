namespace api.Dtos.Documents;

public class CreateFolderDocumentsResponseDto
{
    public FolderItemDto Folder { get; set; } = new();
    public string Path { get; set; } = string.Empty;
}
