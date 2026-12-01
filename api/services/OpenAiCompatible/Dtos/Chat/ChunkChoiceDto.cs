namespace api.Services.OpenAiCompatible.Dtos.Chat;

public class ChunkChoiceDto
{
    public ChunkDeltaDto? Delta { get; set; }
    public string? FinishReason { get; set; }
}
