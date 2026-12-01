namespace api.Services.SearXng.Dtos.Search;

/// <summary>En søgning i SearXNG (GET /search med format=json).</summary>
public sealed class SearchRequestDto
{
    public string Query { get; set; } = string.Empty;

    /// <summary>Sproget, fx "da", eller "all".</summary>
    public string Language { get; set; } = "da";

    /// <summary>Sikker søgning: 0 = fra, 1 = moderat, 2 = streng.</summary>
    public int SafeSearch { get; set; } = 1;

    public int PageNumber { get; set; } = 1;
}
