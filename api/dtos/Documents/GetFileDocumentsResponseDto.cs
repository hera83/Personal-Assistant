namespace api.Dtos.Documents;

/// <summary>
/// En fil med sti og indholdet: teksten i Markdown-filer og for en PDF eller DOCX, der endnu ikke er lavet om, teksten, der er læst ud af filen
/// (TextExtracted, step 25). TextTruncated er sat, når teksten er afkortet. Conversion siger, hvad filen er lavet af, eller hvorfor den ikke
/// kunne laves om til Markdown (step 54), og er null for en fil, der altid har været Markdown.
/// </summary>
public class GetFileDocumentsResponseDto
{
    public FileItemDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;
    public string FolderPath { get; set; } = string.Empty;
    public List<BreadcrumbItemDto> Breadcrumbs { get; set; } = [];
    public bool IsText { get; set; }
    public string? Text { get; set; }
    public bool TextTruncated { get; set; }
    public bool TextExtracted { get; set; }
    public int ChunkCount { get; set; }
    public int VersionCount { get; set; }
    public ConversionItemDto? Conversion { get; set; }
}
