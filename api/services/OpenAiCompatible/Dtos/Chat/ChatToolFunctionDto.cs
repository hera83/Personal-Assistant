using System.Text.Json;

namespace api.Services.OpenAiCompatible.Dtos.Chat;

public class ChatToolFunctionDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public JsonElement Parameters { get; set; }
}
