namespace api.Repositories.Meetings.Dtos;

public class MeetingNoteDto
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public long? AtMs { get; set; }
    public DateTime CreatedAt { get; set; }
}
