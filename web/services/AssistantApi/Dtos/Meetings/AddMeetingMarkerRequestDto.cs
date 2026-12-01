namespace web.Services.AssistantApi.Dtos.Meetings;

public class AddMeetingMarkerRequestDto
{
    public string Kind { get; set; } = MeetingMarkerKinds.Decision;

    /// <summary>Tidspunktet i optagelsen. Uden det bruger api tidspunktet nu, mens der optages.</summary>
    public long? AtMs { get; set; }

    public string? Text { get; set; }
}
