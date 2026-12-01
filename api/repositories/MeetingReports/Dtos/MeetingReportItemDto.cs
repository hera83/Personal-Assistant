using api.Data.Models;

namespace api.Repositories.MeetingReports.Dtos;

public class MeetingReportItemDto
{
    public Guid Id { get; set; }
    public MeetingReportItemKind Kind { get; set; }
    public string Text { get; set; } = string.Empty;
    public MeetingItemOrigin Origin { get; set; }
    public List<long> SourceMs { get; set; } = [];
    public int Ordinal { get; set; }

    /// <summary>Et forslag under mødet (step 17), eller null for referatets egne punkter.</summary>
    public LiveSuggestionStatus? LiveStatus { get; set; }
}
