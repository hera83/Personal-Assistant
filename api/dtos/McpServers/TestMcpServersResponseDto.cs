namespace api.Dtos.McpServers;

/// <summary>Resultatet af Test forbindelse. Ok er false, når serveren ikke svarer. Message fortæller også om nye og ændrede værktøjer.</summary>
public class TestMcpServersResponseDto
{
    public bool Ok { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Version { get; set; }
    public DateTime CheckedAt { get; set; }
}
