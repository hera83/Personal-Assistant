namespace api.Services.Ollama.Dtos.Chat;

/// <summary>Et værktøj i /api/chat: {"type":"function","function":{...}}.</summary>
public class ToolDto
{
    public string Type { get; set; } = "function";
    public ToolFunctionDto Function { get; set; } = new();
}
