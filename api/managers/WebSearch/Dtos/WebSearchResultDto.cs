namespace api.Managers.WebSearch.Dtos;

/// <summary>Resultatet af en websøgning. Results er kun udfyldt, når Outcome er Success.</summary>
public class WebSearchResultDto
{
    public WebSearchOutcome Outcome { get; set; }
    public string Query { get; set; } = string.Empty;
    public List<WebSearchHitDto> Results { get; set; } = [];

    /// <summary>Korte svar fra søgemaskinerne, fx en omregning.</summary>
    public List<string> Answers { get; set; } = [];

    public List<string> Suggestions { get; set; } = [];
}
