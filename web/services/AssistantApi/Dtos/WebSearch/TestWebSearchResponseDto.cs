namespace web.Services.AssistantApi.Dtos.WebSearch;

/// <summary>Resultatet af Test forbindelse. Ok er false, når søgetjenesten ikke svarer.</summary>
public class TestWebSearchResponseDto
{
    public bool Ok { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Version { get; set; }
    public DateTime CheckedAt { get; set; }
}
