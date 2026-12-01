namespace api.Dtos.Realtime;

/// <summary>Oplæsningen af svaret begynder. Lyden kommer som binære rammer med PCM16 mono i SampleRate.</summary>
public class AudioStartMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.AudioStart;
    public Guid? MessageId { get; set; }
    public int SampleRate { get; set; }
    public string Format { get; set; } = "pcm16";
}
