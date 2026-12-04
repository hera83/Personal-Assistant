using api.Repositories.DocumentFiles.Dtos;

namespace api.Managers.Documents.Dtos;

/// <summary>En fil med sti og indholdet (højst DocumentManager.MaxViewChars tegn). IsText er sat for Markdown, som kan rettes.</summary>
public class DocumentFileViewDto
{
    public DocumentFileDto File { get; set; } = new();
    public string Path { get; set; } = string.Empty;
    public string FolderPath { get; set; } = string.Empty;
    public List<DocumentBreadcrumbDto> Breadcrumbs { get; set; } = [];
    public bool IsText { get; set; }

    /// <summary>Indholdet. For PDF og DOCX teksten, der er læst ud af filen (TextExtracted), og null for andre filer.</summary>
    public string? Text { get; set; }

    public bool TextTruncated { get; set; }

    /// <summary>Teksten er læst ud af en PDF eller DOCX uden opsætning (step 25).</summary>
    public bool TextExtracted { get; set; }

    /// <summary>Antal afsnit i søgeindekset.</summary>
    public int ChunkCount { get; set; }

    public int VersionCount { get; set; }

    /// <summary>Hvordan filen blev Markdown, eller hvorfor den ikke kunne (step 54). null, når filen ikke er lavet om.</summary>
    public DocumentFileConversionDto? Conversion { get; set; }
}
