using System.Text.Json;
using System.Text.Json.Serialization;

namespace api.Dtos.Conversations;

/// <summary>Et værktøjskald i et svar, som det blev vist i samtalen.</summary>
public class ConversationToolCallItemDto
{
    public string CallId { get; set; } = string.Empty;

    /// <summary>Funktionen, fx "calculate".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Værktøjets navn til brugeren, fx "Lommeregner".</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Navnet på den eksterne MCP-server, værktøjet kommer fra, eller null for de indbyggede værktøjer (step 39).</summary>
    public string? Source { get; set; }

    public JsonElement Arguments { get; set; }
    public bool Ok { get; set; }
    public string? Result { get; set; }
    public string? Error { get; set; }
    public bool? Approved { get; set; }
    public int DurationMs { get; set; }

    /// <summary>Det, kaldet viste i chatten ud over resultatet, fx et diagram (step 95 og 98: JSON med en <c>type</c>, <c>chart</c> eller <c>diagram</c>), eller null.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonElement? Display { get; set; }
}
