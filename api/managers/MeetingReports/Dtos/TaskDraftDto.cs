namespace api.Managers.MeetingReports.Dtos;

/// <summary>En opgave fra modellen: hvem og hvornår, når det blev sagt.</summary>
public class TaskDraftDto
{
    public string Text { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
    public bool Decided { get; set; }
    public List<long> SourceMs { get; set; } = [];
}
