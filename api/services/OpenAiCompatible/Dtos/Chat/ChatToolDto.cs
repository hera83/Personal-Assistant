namespace api.Services.OpenAiCompatible.Dtos.Chat;

/// <summary>Et værktøj i chat/completions: {"type":"function","function":{...}}.</summary>
public class ChatToolDto
{
    public string Type { get; set; } = "function";
    public ChatToolFunctionDto Function { get; set; } = new();
}
