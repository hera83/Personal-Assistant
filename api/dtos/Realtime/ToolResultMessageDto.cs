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
}
