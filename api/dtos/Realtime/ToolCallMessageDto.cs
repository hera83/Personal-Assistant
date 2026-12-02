using System.Text.Json;

namespace api.Dtos.Realtime;

/// <summary>Modellen kalder et værktøj. Kommer før en evt. confirmation_request.</summary>
public class ToolCallMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.ToolCall;
    public Guid MessageId { get; set; }
    public string CallId { get; set; } = string.Empty;

    /// <summary>Funktionen, fx "calculate".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Værktøjets navn til brugeren, fx "Lommeregner".</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Navnet på den eksterne MCP-server, værktøjet kommer fra, fx "Dexcom", eller null for de indbyggede værktøjer (step 39). Til statuslinjen i web.</summary>
    public string? Source { get; set; }

    /// <summary>Read, Change eller null for en funktion, der ikke findes.</summary>
    public string? Effect { get; set; }

    public JsonElement Arguments { get; set; }
}
