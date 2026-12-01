namespace api.Repositories.Meetings.Dtos;

/// <summary>Titel og deltagere. Deltagerne erstattes.</summary>
public class UpdateMeetingDto
{
    public string Title { get; set; } = string.Empty;
    public List<MeetingParticipantDto> Participants { get; set; } = [];

    /// <summary>Projektet, mødet hører til (step 18), eller null. Kalderen har tjekket, at det er brugerens.</summary>
    public Guid? ProjectId { get; set; }
}
