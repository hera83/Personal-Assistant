namespace api.Dtos.Realtime;

/// <summary>
/// Oplæsningen af svaret begynder. Lyden kommer som binære rammer med PCM16 mono i SampleRate. Med ReadId er det i stedet lyden til én sætning
/// i en oplæsning af et dokument (step 56, protokol version 7), og MessageId er tom.
/// </summary>
public class AudioStartMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.AudioStart;
    public Guid? MessageId { get; set; }

    /// <summary>Oplæsningen af et dokument, lyden hører til (step 56).</summary>
    public Guid? ReadId { get; set; }

    /// <summary>Sætningen i oplæsningen (0-baseret), lyden hører til (step 56).</summary>
    public int? Index { get; set; }

    public int SampleRate { get; set; }
    public string Format { get; set; } = "pcm16";
}
