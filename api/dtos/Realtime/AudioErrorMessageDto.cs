namespace api.Dtos.Realtime;

/// <summary>Svaret kan ikke læses op (fx ingen rolle Tale ud), men teksten kommer stadig.</summary>
public class AudioErrorMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.AudioError;
    public Guid? MessageId { get; set; }
    public string Message { get; set; } = string.Empty;
}
