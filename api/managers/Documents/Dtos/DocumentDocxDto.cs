namespace api.Managers.Documents.Dtos;

/// <summary>Et Markdown-dokument som Word (step 25): filnavnet med .docx og indholdet.</summary>
public class DocumentDocxDto
{
    public string FileName { get; set; } = string.Empty;
    public byte[] Content { get; set; } = [];
}
