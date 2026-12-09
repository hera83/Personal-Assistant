using System.Text.Json;

namespace web.Services.AssistantApi.Dtos.Conversations;

/// <summary>Et værktøjskald i et svar.</summary>
public class ConversationToolCallDto
{
    public string CallId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Navnet på den eksterne MCP-server, værktøjet kommer fra (step 39), eller null for de indbyggede.</summary>
    public string? Source { get; set; }
    public JsonElement Arguments { get; set; }

    /// <summary>Det, værktøjet viser brugeren uden at sprogmodellen læser det (step 95): fx et diagram (<c>type</c> = <c>chart</c>). Mangler, når værktøjet ikke viser noget.</summary>
    public JsonElement Display { get; set; }
    public bool Ok { get; set; }
    public string? Result { get; set; }
    public string? Error { get; set; }
    public bool? Approved { get; set; }
    public int DurationMs { get; set; }
}
