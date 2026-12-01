namespace web.Services.AssistantApi.Dtos.Meetings;

public class CreateMeetingRequestDto
{
    public string Title { get; set; } = string.Empty;
    public List<MeetingParticipantDto> Participants { get; set; } = [];

    /// <summary>Brugeren har bekræftet, at deltagerne er informeret om optagelsen, og at den gemmes, indtil den slettes.</summary>
    public bool ConsentConfirmed { get; set; }

    /// <summary>Projektet, mødet hører til (step 18), eller null.</summary>
    public Guid? ProjectId { get; set; }
}
