namespace api.Dtos.Meetings;

public class MeetingNoteItemDto
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public long? AtMs { get; set; }
    public DateTime CreatedAt { get; set; }
}
