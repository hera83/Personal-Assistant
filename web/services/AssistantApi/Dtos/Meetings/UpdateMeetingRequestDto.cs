namespace web.Services.AssistantApi.Dtos.Meetings;

public class UpdateMeetingRequestDto
{
    public string Title { get; set; } = string.Empty;
    public List<MeetingParticipantDto> Participants { get; set; } = [];

    /// <summary>Projektet, mødet hører til (step 18), eller null.</summary>
    public Guid? ProjectId { get; set; }
}
