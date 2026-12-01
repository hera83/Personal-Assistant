namespace api.Tools.WebReading.Dtos;

/// <summary>Et stykke af en websides tekst til modellen. NextOffset er null, når resten er med.</summary>
public class WebPageTextDto
{
    public string Url { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string Text { get; set; } = string.Empty;
    public int Offset { get; set; }
    public int TotalChars { get; set; }
    public int? NextOffset { get; set; }

    /// <summary>Siden var større, end appen henter, så slutningen mangler.</summary>
    public bool PageTruncated { get; set; }
}
