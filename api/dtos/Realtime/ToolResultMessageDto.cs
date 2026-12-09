using System.Text.Json;
using System.Text.Json.Serialization;

namespace api.Dtos.Realtime;

/// <summary>Kaldet er færdigt, afvist eller fejlet.</summary>
public class ToolResultMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.ToolResult;
    public Guid MessageId { get; set; }
    public string CallId { get; set; } = string.Empty;
    public bool Ok { get; set; }

    /// <summary>Resultatet som JSON, afkortet til visning.</summary>
    public string? Result { get; set; }

    /// <summary>Fejlen, modellen fik, fx "Brugeren afviste handlingen."</summary>
    public string? Error { get; set; }

    /// <summary>Brugerens svar på bekræftelsen, eller null, når der ikke skulle bekræftes.</summary>
    public bool? Approved { get; set; }

    public int DurationMs { get; set; }

    /// <summary>
    /// Det, brugeren skal se i chatten ud over kaldet, fx et diagram (step 95): JSON med en <c>type</c> (<c>chart</c> for tal, <c>diagram</c> for et procesdiagram i Mermaid, step 98). Kun med, når værktøjet har noget at
    /// vise. Protokollen er den samme (version 10): klienter, der ikke kender feltet, ser bare et vellykket kald.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonElement? Display { get; set; }
}
