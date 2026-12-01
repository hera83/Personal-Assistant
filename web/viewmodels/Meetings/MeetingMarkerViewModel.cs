namespace web.ViewModels.Meetings;

/// <summary>En markering (beslutning eller opgave) på et tidspunkt. Bruges også som JSON til js/meeting.js.</summary>
public class MeetingMarkerViewModel
{
    public Guid Id { get; set; }

    /// <summary>decision eller task.</summary>
    public string Kind { get; set; } = string.Empty;

    public string KindLabel { get; set; } = string.Empty;
    public long AtMs { get; set; }
    public string Timestamp { get; set; } = string.Empty;
    public string Seconds { get; set; } = "0";
    public string? Text { get; set; }
}
