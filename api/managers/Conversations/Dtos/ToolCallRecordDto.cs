using System.Text.Json;
using System.Text.Json.Serialization;
using api.Tools;

namespace api.Managers.Conversations.Dtos;

/// <summary>Et værktøjskald i et svar. Vises i samtalen og gemmes på svaret (ToolCallsJson).</summary>
public class ToolCallRecordDto
{
    public string CallId { get; set; } = string.Empty;

    /// <summary>Funktionen, modellen kaldte, fx "calculate".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Værktøjet, funktionen hører til, fx "calculator". Tom for en funktion, der ikke findes.</summary>
    public string ToolName { get; set; } = string.Empty;

    /// <summary>Navnet, brugeren ser, fx "Lommeregner".</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Hvor værktøjet kommer fra: navnet på den eksterne MCP-server, fx "Dexcom". null for de indbyggede værktøjer (step 39).</summary>
    public string? Source { get; set; }

    public ToolEffect? Effect { get; set; }
    public JsonElement Arguments { get; set; }
    public bool RequiresConfirmation { get; set; }

    /// <summary>Brugerens svar på bekræftelsen, eller null, når der ikke skulle bekræftes.</summary>
    public bool? Approved { get; set; }

    public bool Ok { get; set; }

    /// <summary>Resultatet som JSON, afkortet til visning.</summary>
    public string? Result { get; set; }

    /// <summary>Fejlen, modellen fik, fx "Brugeren afviste handlingen."</summary>
    public string? Error { get; set; }

    public int DurationMs { get; set; }

    /// <summary>
    /// Det, værktøjet vil have vist i chatten, fx et diagram (step 95: JSON med en <c>type</c>). Modellen ser det ikke, og det gemmes på svaret, så
    /// historikken viser det igen.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonElement? Display { get; set; }
}
