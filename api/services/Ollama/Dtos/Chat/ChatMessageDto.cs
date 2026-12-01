namespace api.Services.Ollama.Dtos.Chat;

public class ChatMessageDto
{
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;

    /// <summary>Billeder og lyd som base64. Ollama 0.40 tager også lyd (WAV) her (ollama#19378).</summary>
    public List<string>? Images { get; set; }

    /// <summary>assistant: modellens værktøjskald.</summary>
    public List<ToolCallDto>? ToolCalls { get; set; }

    /// <summary>tool: navnet på funktionen, resultatet kommer fra.</summary>
    public string? ToolName { get; set; }
}
