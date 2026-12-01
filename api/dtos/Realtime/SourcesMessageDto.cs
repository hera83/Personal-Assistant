namespace api.Dtos.Realtime;

/// <summary>Afsnittene fra brugerens dokumenter, svaret fik med. Kommer lige efter assistant_start, når der er nogen.</summary>
public class SourcesMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.Sources;
    public Guid MessageId { get; set; }
    public List<SourceItemDto> Sources { get; set; } = [];
}
