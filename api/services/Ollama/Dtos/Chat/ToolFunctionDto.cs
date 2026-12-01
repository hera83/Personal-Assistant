using System.Text.Json;

namespace api.Services.Ollama.Dtos.Chat;

public class ToolFunctionDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public JsonElement Parameters { get; set; }
}
