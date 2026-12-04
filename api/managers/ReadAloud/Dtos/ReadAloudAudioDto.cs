namespace api.Managers.ReadAloud.Dtos;

/// <summary>Lyden til én sætning: PCM16 mono i SampleRate.</summary>
public class ReadAloudAudioDto
{
    public int SampleRate { get; set; }
    public byte[] Pcm16 { get; set; } = [];
}
