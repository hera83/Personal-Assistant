using System.Text.Json;

namespace web.Services.AssistantApi.Dtos.Conversations;

/// <summary>Et værktøjskald i et svar.</summary>
public class ConversationToolCallDto
{
    public string CallId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public JsonElement Arguments { get; set; }
    public bool Ok { get; set; }
    public string? Result { get; set; }
    public string? Error { get; set; }
    public bool? Approved { get; set; }
    public int DurationMs { get; set; }
}
