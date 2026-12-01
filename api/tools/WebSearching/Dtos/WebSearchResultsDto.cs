namespace api.Tools.WebSearching.Dtos;

/// <summary>Resultatet af search_web.</summary>
public class WebSearchResultsDto
{
    public string Query { get; set; } = string.Empty;
    public List<WebResultDto> Results { get; set; } = [];

    /// <summary>Korte svar fra søgemaskinerne, fx en omregning.</summary>
    public List<string> Answers { get; set; } = [];

    public string? Note { get; set; }
}
