namespace web.ViewModels.Documents;

/// <summary>En tidligere version af en fil.</summary>
public class VersionDocumentsViewModel
{
    public Guid Id { get; set; }
    public Guid FileId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public int Version { get; set; }
    public string SavedText { get; set; } = string.Empty;
    public string SourceText { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public bool IsText { get; set; }
    public string? Text { get; set; }
    public bool TextTruncated { get; set; }

    /// <summary>Falsk for en original i et andet format end filen (step 54): den kan ses, men ikke gendannes.</summary>
    public bool CanRestore { get; set; } = true;

    /// <summary>Originalens type på dansk, fx "PDF", når versionen er en original i et andet format.</summary>
    public string? OriginalFormatText { get; set; }
    public string? Error { get; set; }
}
