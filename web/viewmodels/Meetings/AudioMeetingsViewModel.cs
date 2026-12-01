namespace web.ViewModels.Meetings;

/// <summary>Oversigten over mødelyd: møderne med lyd og størrelsen, så lyden let kan ryddes op.</summary>
public class AudioMeetingsViewModel
{
    public List<MeetingRowViewModel> Items { get; set; } = [];
    public string TotalText { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string? Error { get; set; }
}
