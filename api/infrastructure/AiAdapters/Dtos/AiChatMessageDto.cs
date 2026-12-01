namespace api.Infrastructure.AiAdapters.Dtos;

public class AiChatMessageDto
{
    /// <summary>system, user eller assistant.</summary>
    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    /// <summary>Billeder eller lyd (WAV) som base64 til modeller, der kan det.</summary>
    public List<string> Attachments { get; set; } = [];

    /// <summary>assistant: de værktøjskald, modellen bad om i denne tur.</summary>
    public List<AiToolCallDto> ToolCalls { get; set; } = [];

    /// <summary>tool: id'et på det kald, resultatet hører til.</summary>
    public string? ToolCallId { get; set; }

    /// <summary>tool: navnet på den funktion, resultatet kommer fra.</summary>
    public string? ToolName { get; set; }
}
