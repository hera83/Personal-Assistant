namespace web.Services.AssistantApi.Dtos.Documents;

/// <summary>En tidligere version med indholdet for tekstfiler.</summary>
public class DocumentVersionDto
{
    public DocumentVersionItemDto Version { get; set; } = new();
    public DocumentFileItemDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;
    public bool IsText { get; set; }
    public string? Text { get; set; }
    public bool TextTruncated { get; set; }
}
