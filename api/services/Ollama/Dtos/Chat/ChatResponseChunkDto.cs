namespace api.Services.Ollama.Dtos.Chat;

/// <summary>En linje i det streamede svar fra /api/chat. Tiderne er i nanosekunder.</summary>
public class ChatResponseChunkDto
{
    public ChatMessageDto? Message { get; set; }
    public bool Done { get; set; }
    public string? DoneReason { get; set; }
    public int? PromptEvalCount { get; set; }
    public int? EvalCount { get; set; }
    public long? LoadDuration { get; set; }
    public long? TotalDuration { get; set; }
    public long? EvalDuration { get; set; }
    public string? Error { get; set; }
}
