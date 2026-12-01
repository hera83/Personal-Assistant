namespace api.Dtos.AiServers;

public class TestAiServersResponseDto
{
    public bool Ok { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Version { get; set; }
    public int? ModelCount { get; set; }
    public DateTime CheckedAt { get; set; }
}
