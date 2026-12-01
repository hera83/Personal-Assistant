using System.Text.Json;
using api.Extensions;
using api.Managers.WebSearch.Dtos;
using api.Managers.WebSearch.Interfaces;
using api.Repositories.WebSearchProviders.Dtos;
using api.Repositories.WebSearchProviders.Interfaces;
using api.Services.SearXng.Dtos.Common;
using api.Services.SearXng.Dtos.Search;
using api.Services.SearXng.Interfaces;

namespace api.Managers.WebSearch;

/// <summary>
/// Websøgning: slår søgetjenestens forbindelse op i repositoriet og søger med SearXNG. Kun resultater med http- og https-links
/// kommer med, uden dubletter, med korte uddrag. Fejl fra SearXNG går videre som SearXngException.
/// </summary>
public class WebSearchManager(IWebSearchProviderRepository providers, ISearXngService searXng) : IWebSearchManager
{
    public const int MaxResults = 10;
    private const int TitleChars = 200;
    private const int SnippetChars = 400;

    public async Task<WebSearchResultDto> SearchAsync(string query, int maxResults, CancellationToken cancellationToken = default)
    {
        var connection = await providers.GetConnectionAsync(cancellationToken);
        if (connection is null || !connection.IsActive)
        {
            return new WebSearchResultDto { Outcome = connection is null ? WebSearchOutcome.NotConfigured : WebSearchOutcome.Inactive, Query = query };
        }

        var response = await searXng.SearchAsync(ToSearXngConnection(connection),
            new SearchRequestDto { Query = query.Trim(), Language = connection.Language, SafeSearch = (int)connection.SafeSearch }, cancellationToken);
        var results = response.Results
            .Where(x => Uri.TryCreate(x.Url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            .DistinctBy(x => x.Url)
            .Take(Math.Clamp(maxResults, 1, MaxResults))
            .Select(x => new WebSearchHitDto
            {
                Title = x.Title.ToExcerpt(TitleChars),
                Url = x.Url,
                Snippet = (x.Content ?? string.Empty).ToExcerpt(SnippetChars),
                Engines = string.Join(", ", x.Engines.Count > 0 ? x.Engines : x.Engine is null ? [] : [x.Engine]),
                PublishedDate = x.PublishedDate
            })
            .ToList();

        return new WebSearchResultDto
        {
            Outcome = WebSearchOutcome.Success,
            Query = query,
            Results = results,
            Answers = response.Answers.Select(AnswerText).OfType<string>().Take(3).ToList(),
            Suggestions = response.Suggestions.Take(5).ToList()
        };
    }

    /// <summary>Forbindelsen, som SearXNG-servicen skal have den (connections.md).</summary>
    private static SearXngConnectionDto ToSearXngConnection(WebSearchConnectionDto connection) => new()
    {
        BaseUrl = connection.BaseUrl,
        ApiKey = connection.ApiKey,
        RequestTimeoutSeconds = connection.RequestTimeoutSeconds
    };

    /// <summary>Et svar er tekst i ældre versioner af SearXNG og et objekt med "answer" i nyere.</summary>
    private static string? AnswerText(JsonElement answer) => answer.ValueKind switch
    {
        JsonValueKind.String => answer.GetString(),
        JsonValueKind.Object when answer.TryGetProperty("answer", out var text) && text.ValueKind == JsonValueKind.String => text.GetString(),
        _ => null
    };
}
