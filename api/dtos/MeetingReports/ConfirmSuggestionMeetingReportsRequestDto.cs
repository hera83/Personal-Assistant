using System.ComponentModel.DataAnnotations;

namespace api.Dtos.MeetingReports;

/// <summary>Bekræft et forslag under mødet (step 17). Med text rettes forslaget først. Assignee og DueDate bruges kun for opgaver.</summary>
public class ConfirmSuggestionMeetingReportsRequestDto
{
    [StringLength(1000, ErrorMessage = "Teksten må højst være {1} tegn.")]
    public string? Text { get; set; }

    [StringLength(200, ErrorMessage = "Den ansvarlige må højst være {1} tegn.")]
    public string? Assignee { get; set; }

    public DateOnly? DueDate { get; set; }
}
