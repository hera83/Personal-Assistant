namespace api.Dtos.Realtime;

/// <summary>Oplæsningen er færdig eller stoppet. Der kommer ikke mere lyd til svaret.</summary>
public class AudioEndMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.AudioEnd;
    public Guid? MessageId { get; set; }
}
