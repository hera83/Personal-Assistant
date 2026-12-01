namespace api.Dtos.Documents;

public class RestoreVersionDocumentsResponseDto
{
    public FileItemDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;
}
