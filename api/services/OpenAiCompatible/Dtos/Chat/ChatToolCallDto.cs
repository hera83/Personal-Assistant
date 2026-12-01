namespace api.Services.OpenAiCompatible.Dtos.Chat;

/// <summary>Et værktøjskald i en assistent-besked. Argumenterne er en JSON-tekst.</summary>
public class ChatToolCallDto
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = "function";
    public ChatToolCallFunctionDto Function { get; set; } = new();
}
