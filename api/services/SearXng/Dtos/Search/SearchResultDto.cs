using System.Text.Json.Serialization;

namespace api.Services.SearXng.Dtos.Search;

/// <summary>Ét resultat i svaret fra SearXNG.</summary>
public sealed class SearchResultDto
{
    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    /// <summary>Uddraget fra søgemaskinen. Kan mangle.</summary>
    [JsonPropertyName("content")]
    public string? Content { get; set; }

    [JsonPropertyName("engine")]
    public string? Engine { get; set; }

    [JsonPropertyName("engines")]
    public List<string> Engines { get; set; } = [];

    [JsonPropertyName("score")]
    public double? Score { get; set; }

    [JsonPropertyName("category")]
    public string? Category { get; set; }

    /// <summary>Udgivelsesdatoen som tekst, når søgemaskinen kender den.</summary>
    [JsonPropertyName("publishedDate")]
    public string? PublishedDate { get; set; }
}
