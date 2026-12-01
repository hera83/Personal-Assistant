using api.Repositories.Meetings.Dtos;

namespace api.Managers.Meetings.Dtos;

/// <summary>Et nyt møde eller rettelser: titel og deltagere. Et nyt møde kræver samtykke.</summary>
public class NewMeetingDto
{
    public string Title { get; set; } = string.Empty;
    public List<MeetingParticipantDto> Participants { get; set; } = [];

    /// <summary>Brugeren har bekræftet, at deltagerne er informeret om optagelsen, og at den gemmes, indtil den slettes.</summary>
    public bool ConsentConfirmed { get; set; }

    /// <summary>Projektet, mødet hører til (step 18), eller null. Ved Ret erstatter det mødets projekt.</summary>
    public Guid? ProjectId { get; set; }
}
