namespace web.ViewModels.Documents;

/// <summary>En fil: indholdet (Markdown, tekst eller CSV) eller en henvisning til download.</summary>
public class FileDocumentsViewModel
{
    public Guid Id { get; set; }
    public Guid FolderId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public List<BreadcrumbViewModel> Breadcrumbs { get; set; } = [];

    /// <summary>markdown, text, csv, pdf eller docx.</summary>
    public string Kind { get; set; } = string.Empty;
    public string KindText { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public bool IsText { get; set; }

    /// <summary>Et Markdown-dokument, der kan hentes som Word (step 25).</summary>
    public bool IsMarkdown { get; set; }
    public string? Text { get; set; }
    public bool TextTruncated { get; set; }

    /// <summary>Teksten er læst ud af en PDF eller DOCX (step 25).</summary>
    public bool TextExtracted { get; set; }
    public string SizeText { get; set; } = string.Empty;
    public string SourceText { get; set; } = string.Empty;
    public string ContentSourceText { get; set; } = string.Empty;
    public int Version { get; set; }
    public int VersionCount { get; set; }
    public string UpdatedText { get; set; } = string.Empty;
    public string IndexText { get; set; } = string.Empty;
    public SourceViewModel? Source { get; set; }

    /// <summary>Hvad filen er lavet af (step 54), eller null for en fil, der altid har været Markdown.</summary>
    public ConversionViewModel? Conversion { get; set; }
    public string? Message { get; set; }
    public string? Error { get; set; }
}
