namespace web.ViewModels.Meetings;

public class MeetingParticipantViewModel
{
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }

    /// <summary>Forbogstaverne til cirklen, fx "ES".</summary>
    public string Initials { get; set; } = string.Empty;
}
