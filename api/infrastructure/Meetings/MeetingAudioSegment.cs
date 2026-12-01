namespace api.Infrastructure.Meetings;

/// <summary>En ytring fra mødets lyd: tidspunkterne i optagelsen og lyden som PCM16 mono i 16 kHz.</summary>
public sealed record MeetingAudioSegment(long StartMs, long EndMs, byte[] Pcm16);
