namespace api.Services.OpenAiCompatible.Dtos.Chat;

public class ChunkDeltaDto
{
    public string? Role { get; set; }
    public string? Content { get; set; }
    public List<ChunkToolCallDto>? ToolCalls { get; set; }
}
