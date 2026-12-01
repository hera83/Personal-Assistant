namespace api.Tools.WebSearching.Dtos;

/// <summary>Ét søgeresultat til modellen.</summary>
public class WebResultDto
{
    public int Number { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Snippet { get; set; } = string.Empty;
    public string? PublishedDate { get; set; }
}
