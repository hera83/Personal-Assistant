namespace api.Repositories.Meetings.Dtos;

public class CreateMeetingDto
{
    public string Title { get; set; } = string.Empty;
    public Guid? FolderId { get; set; }
    public DateTime ConsentConfirmedAt { get; set; }
    public List<MeetingParticipantDto> Participants { get; set; } = [];

    /// <summary>Projektet, mødet hører til (step 18), eller null. Kalderen har tjekket, at det er brugerens.</summary>
    public Guid? ProjectId { get; set; }
}
