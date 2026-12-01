namespace api.Services.Ollama.Dtos.Chat;

/// <summary>Et værktøjskald i message.tool_calls. Ollama 0.40 sender et id (fx call_z99wkan0) og argumenterne som objekt.</summary>
public class ToolCallDto
{
    public string? Id { get; set; }
    public ToolCallFunctionDto Function { get; set; } = new();
}
