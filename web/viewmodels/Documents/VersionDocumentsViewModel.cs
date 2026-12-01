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
}
