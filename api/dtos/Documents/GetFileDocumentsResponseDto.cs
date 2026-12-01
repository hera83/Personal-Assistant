namespace api.Dtos.Documents;

/// <summary>
/// En fil med sti og indholdet: teksten i tekstfiler og for PDF og DOCX teksten, der er læst ud af filen (TextExtracted, step 25).
/// TextTruncated er sat, når teksten er afkortet.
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
}
