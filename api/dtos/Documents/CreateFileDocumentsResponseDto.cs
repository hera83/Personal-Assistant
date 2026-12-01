namespace api.Dtos.Documents;

public class CreateFileDocumentsResponseDto
{
    public FileItemDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;
}
