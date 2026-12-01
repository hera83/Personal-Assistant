namespace api.Dtos.Documents;

/// <summary>En tidligere version med indholdet for tekstfiler.</summary>
public class GetVersionDocumentsResponseDto
{
    public VersionItemDto Version { get; set; } = new();
    public FileItemDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;
    public bool IsText { get; set; }
    public string? Text { get; set; }
    public bool TextTruncated { get; set; }
}
