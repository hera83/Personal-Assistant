namespace api.Tools.DocumentWriting.Dtos;

/// <summary>
/// Resultatet af en ændring i brugerens dokumenter: den fulde sti efter ændringen, hvor den ligger (roden: Dokumenthotel, Møder eller Projekter),
/// siden i web (Link) og en besked, der siger, hvor brugeren kan se den (step 52). Modellen siger først, at noget er gemt, når den har fået dette svar,
/// og nævner stien.
/// </summary>
public class DocumentChangeDto
{
    public string Path { get; set; } = string.Empty;

    /// <summary>Roden, stien ligger i, fx "Dokumenthotel".</summary>
    public string Location { get; set; } = string.Empty;

    /// <summary>Siden i web: /Documents/File/&lt;id&gt; for en fil og /Documents/Index/&lt;id&gt; for en mappe.</summary>
    public string Link { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Hvad der blev rettet i stien (step 63), fx at roden hedder Dokumenthotel, eller at filen fik endelsen .md. null, når stien var rigtig.
    /// Står også i Message, så modellen nævner den rigtige sti.
    /// </summary>
    public string? PathNote { get; set; }
}
