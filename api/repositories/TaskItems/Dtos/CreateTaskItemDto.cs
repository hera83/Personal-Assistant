using api.Data.Models;

namespace api.Repositories.TaskItems.Dtos;

public class CreateTaskItemDto
{
    public Guid? MeetingId { get; set; }
    public Guid? MeetingReportId { get; set; }

    /// <summary>Projektet, opgaven oprettes i (step 18). Kalderen har tjekket, at det er brugerens.</summary>
    public Guid? ProjectId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
    public MeetingItemOrigin Origin { get; set; } = MeetingItemOrigin.Decided;
    public List<long> SourceMs { get; set; } = [];

    /// <summary>Et forslag under mødet (step 17), eller null.</summary>
    public LiveSuggestionStatus? LiveStatus { get; set; }
}
