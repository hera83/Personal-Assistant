namespace api.Dtos.Realtime;

/// <summary>Nogen sagde assistentens navn i mødet (step 15). Svaret følger som assistant_start, assistant_delta og oplæsningen.</summary>
public class MeetingWakeMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.MeetingWake;
    public Guid MeetingId { get; set; }
    public string Question { get; set; } = string.Empty;
    public long AtMs { get; set; }
}
