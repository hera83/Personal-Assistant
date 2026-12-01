using api.Managers.WebSearch.Dtos;

namespace api.Managers.WebSearch.Interfaces;

/// <summary>Websøgning via søgetjenesten under Indstillinger → Websøgning (Documents/WebSearch.md). Bruges af værktøjet Søg på nettet.</summary>
public interface IWebSearchManager
{
    Task<WebSearchResultDto> SearchAsync(string query, int maxResults, CancellationToken cancellationToken = default);
}
