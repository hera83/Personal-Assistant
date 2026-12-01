namespace web.ViewModels.Meetings;

/// <summary>En note med evt. tidspunkt. Bruges også som JSON til js/meeting.js.</summary>
public class MeetingNoteViewModel
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public long? AtMs { get; set; }
    public string? Timestamp { get; set; }
    public string? Seconds { get; set; }
}
