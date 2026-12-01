namespace api.Services.OpenAiCompatible.Dtos.Chat;

public class ChatCompletionMessageDto
{
    public string Role { get; set; } = string.Empty;

    /// <summary>En tekst, eller en liste af ContentPartDto, når der er billeder med. null for en assistent-besked med kun værktøjskald.</summary>
    public object? Content { get; set; } = string.Empty;

    /// <summary>assistant: modellens værktøjskald.</summary>
    public List<ChatToolCallDto>? ToolCalls { get; set; }

    /// <summary>tool: id'et på det kald, resultatet hører til.</summary>
    public string? ToolCallId { get; set; }
}
