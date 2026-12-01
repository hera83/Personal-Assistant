namespace web.ViewModels.Documents;

/// <summary>Afsnittet fra en kilde i et svar, som vises øverst, når filen åbnes fra kilden.</summary>
public class SourceViewModel
{
    public int Ordinal { get; set; }
    public string? Heading { get; set; }
    public string Content { get; set; } = string.Empty;
}
