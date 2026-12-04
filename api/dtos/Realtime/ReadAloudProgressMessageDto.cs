namespace api.Dtos.Realtime;

/// <summary>Hvor langt oplæsningen er nået (Index er sætningen, der læses nu, 0-baseret), og om den kører (playing) eller holder pause (paused).</summary>
public class ReadAloudProgressMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.ReadAloudProgress;
    public Guid ReadId { get; set; }
    public int Index { get; set; }
    public int Sentences { get; set; }
    public string State { get; set; } = string.Empty;
}
