namespace web.Services.AssistantApi.Dtos.McpServers;

/// <summary>Resultatet af Test forbindelse. Ok er false, når serveren ikke svarer.</summary>
public class TestMcpServerResponseDto
{
    public bool Ok { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Version { get; set; }
    public DateTime CheckedAt { get; set; }
}
