namespace api.Dtos.Meetings;

public class MeetingAudioItemDto
{
    public Guid FileId { get; set; }
    public string Name { get; set; } = string.Empty;
    public long SizeBytes { get; set; }

    /// <summary>Lyden ligger i papirkurven under Dokumenter.</summary>
    public bool InTrash { get; set; }
}
