namespace api.Services.WebPage.Dtos.Pages;

/// <summary>En webside som læsbar tekst.</summary>
public sealed class WebPageDto
{
    /// <summary>Adressen, der blev bedt om.</summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>Adressen efter omdirigeringer.</summary>
    public string FinalUrl { get; set; } = string.Empty;

    public string? Title { get; set; }

    public string Text { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    /// <summary>Siden var større end WebPage:MaxBytes, så kun starten er læst.</summary>
    public bool Truncated { get; set; }
}
