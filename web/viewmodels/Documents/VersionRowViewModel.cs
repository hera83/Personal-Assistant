namespace web.ViewModels.Documents;

public class VersionRowViewModel
{
    public Guid Id { get; set; }
    public int Version { get; set; }
    public string SavedText { get; set; } = string.Empty;
    public string SizeText { get; set; } = string.Empty;
    public string SourceText { get; set; } = string.Empty;
}
