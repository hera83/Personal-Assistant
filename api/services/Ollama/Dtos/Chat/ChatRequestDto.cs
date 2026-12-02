using System.Text.Json;

namespace api.Services.Ollama.Dtos.Chat;

/// <summary>POST /api/chat.</summary>
public class ChatRequestDto
{
    public string Model { get; set; } = string.Empty;
    public List<ChatMessageDto> Messages { get; set; } = [];
    public bool Stream { get; set; } = true;
    public ChatOptionsDto? Options { get; set; }
    public string? KeepAlive { get; set; }
    public bool? Think { get; set; }

    /// <summary>Et JSON-skema, svaret tvinges til at følge. null, når svaret er almindelig tekst.</summary>
    public JsonElement? Format { get; set; }

    /// <summary>Værktøjer, modellen må kalde. null, når der ingen er.</summary>
    public List<ToolDto>? Tools { get; set; }
}
