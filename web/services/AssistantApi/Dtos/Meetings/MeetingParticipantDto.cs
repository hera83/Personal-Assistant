namespace web.Services.AssistantApi.Dtos.Meetings;

/// <summary>En deltager i et møde. E-mailen bruges, når referatet deles (step 20).</summary>
public class MeetingParticipantDto
{
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
}
