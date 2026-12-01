namespace api.Dtos.Realtime;

/// <summary>Et stykke af svaret.</summary>
public class AssistantDeltaMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.AssistantDelta;
    public Guid MessageId { get; set; }
    public string Text { get; set; } = string.Empty;
}
