namespace api.Dtos.Realtime;

/// <summary>
/// Oplæsningen er færdig eller stoppet. Der kommer ikke mere lyd til svaret. Med ReadId er lyden til sætningen Index i en oplæsning af et
/// dokument sendt (step 56).
/// </summary>
public class AudioEndMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.AudioEnd;
    public Guid? MessageId { get; set; }
    public Guid? ReadId { get; set; }
    public int? Index { get; set; }
}
