namespace api.Dtos.Documents;

public class UpdateFileContentDocumentsResponseDto
{
    public FileItemDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;
}
