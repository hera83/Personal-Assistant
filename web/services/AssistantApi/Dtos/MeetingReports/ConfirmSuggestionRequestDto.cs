namespace web.Services.AssistantApi.Dtos.MeetingReports;

/// <summary>Bekræft et forslag under mødet (step 17). Med Text rettes forslaget først. Assignee og DueDate kun for opgaver.</summary>
public class ConfirmSuggestionRequestDto
{
    public string? Text { get; set; }
    public string? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
}
