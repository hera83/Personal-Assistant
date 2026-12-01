namespace api.Dtos.WebSearch;

public class GetWebSearchResponseDto
{
    /// <summary>Søgetjenesten, eller null, når websøgning ikke er sat op.</summary>
    public WebSearchProviderItemDto? Provider { get; set; }

    public List<ProviderTypeItemDto> ProviderTypes { get; set; } = [];
}
