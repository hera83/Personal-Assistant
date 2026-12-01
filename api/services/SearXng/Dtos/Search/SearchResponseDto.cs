using System.Text.Json;
using System.Text.Json.Serialization;

namespace api.Services.SearXng.Dtos.Search;

/// <summary>Svaret fra GET /search?format=json. Felterne hedder, som SearXNG skriver dem.</summary>
public sealed class SearchResponseDto
{
    [JsonPropertyName("query")]
    public string Query { get; set; } = string.Empty;

    [JsonPropertyName("number_of_results")]
    public double NumberOfResults { get; set; }

    [JsonPropertyName("results")]
    public List<SearchResultDto> Results { get; set; } = [];

    /// <summary>Korte svar fra søgemaskinerne. Tekst i ældre versioner og objekter med "answer" i nyere.</summary>
    [JsonPropertyName("answers")]
    public List<JsonElement> Answers { get; set; } = [];

    [JsonPropertyName("suggestions")]
    public List<string> Suggestions { get; set; } = [];

    /// <summary>Søgemaskiner, der ikke svarede, som par af navn og fejl.</summary>
    [JsonPropertyName("unresponsive_engines")]
    public List<List<string>> UnresponsiveEngines { get; set; } = [];
}
