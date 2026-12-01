using api.Data.Models;

namespace api.Repositories.MeetingReports.Dtos;

/// <summary>Et punkt, der gemmes i referatet. Rækkefølgen er listens.</summary>
public class SaveMeetingReportItemDto
{
    public MeetingReportItemKind Kind { get; set; }
    public string Text { get; set; } = string.Empty;
    public MeetingItemOrigin Origin { get; set; } = MeetingItemOrigin.Suggested;
    public List<long> SourceMs { get; set; } = [];

    /// <summary>Et forslag under mødet (step 17). Brugerens rettelser beholder Confirmed, så referatet beholder punktet, når det laves igen.</summary>
    public LiveSuggestionStatus? LiveStatus { get; set; }
}
