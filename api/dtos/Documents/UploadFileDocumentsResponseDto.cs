namespace api.Dtos.Documents;

public class UploadFileDocumentsResponseDto
{
    public FileItemDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;
}
