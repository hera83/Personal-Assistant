using api.Repositories.DocumentFiles.Dtos;

namespace api.Managers.Documents.Dtos;

/// <summary>En tidligere version med indholdet for tekstfiler.</summary>
public class DocumentVersionViewDto
{
    public DocumentFileVersionDto Version { get; set; } = new();
    public DocumentFileDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;
    public bool IsText { get; set; }
    public string? Text { get; set; }
    public bool TextTruncated { get; set; }
}
