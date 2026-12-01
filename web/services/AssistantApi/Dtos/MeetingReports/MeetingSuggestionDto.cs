namespace web.Services.AssistantApi.Dtos.MeetingReports;

/// <summary>
/// Et forslag under mødet fra MeetingReports/GetSuggestions (step 17). Kind er Decision eller Task, og Status Suggested, Confirmed eller
/// Rejected. Assignee og DueDate kun for opgaver.
/// </summary>
public class MeetingSuggestionDto
{
    public Guid Id { get; set; }
    public Guid MeetingId { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
    public bool Decided { get; set; }
    public List<long> SourceMs { get; set; } = [];
    public string Status { get; set; } = string.Empty;
}
