namespace api.Infrastructure.AiAdapters.Dtos;

/// <summary>Lyden til én sætning som PCM16 mono (little-endian).</summary>
public class AiSpeechResultDto
{
    public int SampleRate { get; set; }

    public byte[] Pcm16 { get; set; } = [];
}
