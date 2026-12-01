namespace api.Managers.WebSearch.Dtos;

/// <summary>Ét søgeresultat: titlen, linket, uddraget og de søgemaskiner, der fandt det.</summary>
public class WebSearchHitDto
{
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Snippet { get; set; } = string.Empty;
    public string Engines { get; set; } = string.Empty;
    public string? PublishedDate { get; set; }
}
