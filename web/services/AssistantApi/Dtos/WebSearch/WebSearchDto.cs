namespace web.Services.AssistantApi.Dtos.WebSearch;

/// <summary>Svaret fra WebSearch/Get.</summary>
public class WebSearchDto
{
    /// <summary>Null, når websøgning ikke er sat op.</summary>
    public WebSearchProviderDto? Provider { get; set; }

    public List<WebSearchProviderTypeDto> ProviderTypes { get; set; } = [];
}
