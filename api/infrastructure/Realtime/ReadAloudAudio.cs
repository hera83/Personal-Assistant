namespace api.Infrastructure.Realtime;

/// <summary>Lyden til én sætning i en oplæsning: PCM16 mono i SampleRate.</summary>
public sealed record ReadAloudAudio(int SampleRate, byte[] Pcm16);
