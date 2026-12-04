namespace api.Dtos.Documents;

/// <summary>
/// Hvad en fil er lavet af (step 54): originalens navn og endelse, originalens version, når den stadig findes (de ældste versioner ryddes op
/// efter 20), og det, der ikke kom med. Error er sat, når filen ikke kunne laves om til Markdown.
/// </summary>
public class ConversionItemDto
{
    public string ConvertedFrom { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public int? OriginalVersion { get; set; }
    public Guid? OriginalVersionId { get; set; }
    public List<string> Warnings { get; set; } = [];
    public string? Error { get; set; }
    public DateTime ConvertedAt { get; set; }
}
