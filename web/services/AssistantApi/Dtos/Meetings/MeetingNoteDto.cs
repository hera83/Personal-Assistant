namespace web.Services.AssistantApi.Dtos.Meetings;

public class MeetingNoteDto
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>Tidspunktet i optagelsen (ms), eller null for en note uden tidspunkt.</summary>
    public long? AtMs { get; set; }

    public DateTime CreatedAt { get; set; }
}
