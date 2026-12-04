namespace web.ViewModels.Documents;

public class VersionRowViewModel
{
    public Guid Id { get; set; }
    public int Version { get; set; }
    public string SavedText { get; set; } = string.Empty;
    public string SizeText { get; set; } = string.Empty;
    public string SourceText { get; set; } = string.Empty;

    /// <summary>Falsk for en original i et andet format end filen, fx PDF'en en Markdown-fil er lavet af (step 54). Den kan kun ses.</summary>
    public bool CanRestore { get; set; } = true;

    /// <summary>"Original (PDF)" for en original i et andet format, ellers null.</summary>
    public string? OriginalText { get; set; }
}
