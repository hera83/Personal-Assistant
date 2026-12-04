namespace web.ViewModels.Documents;

/// <summary>
/// Filsidens linje om, hvad filen er lavet af (step 54): "Lavet af Rapport.docx (Word)", originalens version, når den stadig findes,
/// det, der ikke kom med, og fejlen, når filen ikke kunne laves om til Markdown.
/// </summary>
public class ConversionViewModel
{
    /// <summary>Originalens navn, fx "Rapport.docx".</summary>
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>Originalens type på dansk, fx "Word".</summary>
    public string FormatText { get; set; } = string.Empty;
    public string ConvertedText { get; set; } = string.Empty;
    public Guid? OriginalVersionId { get; set; }
    public int? OriginalVersion { get; set; }
    public List<string> Warnings { get; set; } = [];

    /// <summary>"Kunne ikke laves om til Markdown: …", når filen ikke kunne laves om.</summary>
    public string? Error { get; set; }
}
