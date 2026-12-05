namespace api.Dtos.Realtime;

/// <summary>
/// En oplæsning af et dokument begynder (step 56). Lyden kommer sætning for sætning som audio_start med readId, binære rammer og audio_end.
/// Title er filens navn, og FileId bruges til linket til dokumentet. Skipping (step 60, valgfri for klienten) er navnene på det, der springes
/// over, fx "indholdsfortegnelsen" og "tabellerne". Tom, når det hele læses op. Part (step 61) er den del, oplæsningen begynder i, eller null.
/// </summary>
public class ReadAloudStartMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.ReadAloudStart;
    public Guid ReadId { get; set; }
    public Guid FileId { get; set; }
    public string Path { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int Sentences { get; set; }
    public List<string> Skipping { get; set; } = [];
    public ReadAloudPartItemDto? Part { get; set; }
}
