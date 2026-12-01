namespace web.ViewModels.Meetings;

public class IndexMeetingsViewModel
{
    public List<MeetingRowViewModel> Items { get; set; } = [];

    /// <summary>Den samlede mødelyd, fx "12,4 MB", til linket til oversigten.</summary>
    public string AudioTotalText { get; set; } = string.Empty;

    public string? Message { get; set; }
    public string? Error { get; set; }
}
