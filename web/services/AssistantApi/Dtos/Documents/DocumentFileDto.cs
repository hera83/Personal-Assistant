namespace web.Services.AssistantApi.Dtos.Documents;

/// <summary>En fil med sti og, for tekstfiler, indholdet.</summary>
public class DocumentFileDto
{
    public DocumentFileItemDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;
    public string FolderPath { get; set; } = string.Empty;
    public List<DocumentBreadcrumbDto> Breadcrumbs { get; set; } = [];
    public bool IsText { get; set; }
    public string? Text { get; set; }
    public bool TextTruncated { get; set; }

    /// <summary>For PDF og DOCX: teksten er læst ud af filen uden opsætning (step 25).</summary>
    public bool TextExtracted { get; set; }
    public int ChunkCount { get; set; }
    public int VersionCount { get; set; }
}
