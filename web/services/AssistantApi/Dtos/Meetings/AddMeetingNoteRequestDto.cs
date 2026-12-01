namespace web.Services.AssistantApi.Dtos.Meetings;

public class AddMeetingNoteRequestDto
{
    public string Text { get; set; } = string.Empty;

    /// <summary>Tidspunktet i optagelsen. Uden det bruger api tidspunktet nu, mens der optages.</summary>
    public long? AtMs { get; set; }
}
