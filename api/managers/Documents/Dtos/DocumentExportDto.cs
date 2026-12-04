namespace api.Managers.Documents.Dtos;

/// <summary>Et Markdown-dokument i et andet format (step 55): filnavnet med den nye endelse, indholdstypen og indholdet.</summary>
public class DocumentExportDto
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public byte[] Content { get; set; } = [];
}
