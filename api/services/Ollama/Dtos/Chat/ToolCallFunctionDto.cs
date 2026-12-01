using System.Text.Json;

namespace api.Services.Ollama.Dtos.Chat;

public class ToolCallFunctionDto
{
    public int? Index { get; set; }
    public string Name { get; set; } = string.Empty;
    public JsonElement Arguments { get; set; }
}
