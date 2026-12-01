using api.Services.SearXng.Dtos.Common;
using api.Services.SearXng.Dtos.Config;
using api.Services.SearXng.Dtos.Search;

namespace api.Services.SearXng.Interfaces;

/// <summary>En SearXNG-instans, som en administrator har sat op under Indstillinger → Websøgning (Documents/SearXng.md).</summary>
public interface ISearXngService
{
    Task<ConfigResponseDto> GetConfigAsync(SearXngConnectionDto connection, CancellationToken cancellationToken = default);
    Task<SearchResponseDto> SearchAsync(SearXngConnectionDto connection, SearchRequestDto request, CancellationToken cancellationToken = default);
}
