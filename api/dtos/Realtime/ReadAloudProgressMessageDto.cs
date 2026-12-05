namespace api.Dtos.Realtime;

/// <summary>
/// Hvor langt oplæsningen er nået (Index er sætningen, der læses nu, 0-baseret), og om den kører (playing) eller holder pause (paused).
/// Part er den del, der læses nu (step 61), eller null. Skipped er sand, når brugeren sprang over: lyden, browseren har i kø, smides væk, og
/// oplæsningen fortsætter ved Index.
/// </summary>
public class ReadAloudProgressMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.ReadAloudProgress;
    public Guid ReadId { get; set; }
    public int Index { get; set; }
    public int Sentences { get; set; }
    public string State { get; set; } = string.Empty;
    public ReadAloudPartItemDto? Part { get; set; }
    public bool Skipped { get; set; }
}
