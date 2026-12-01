namespace api.Managers.MeetingReports.Dtos;

/// <summary>Brugerens rettelse af et forslag under mødet (step 17). Ansvarlig og frist bruges kun for opgaver.</summary>
public class EditSuggestionDto
{
    public string Text { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
}
