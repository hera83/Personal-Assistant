using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Meetings;

/// <summary>Bekræft eller Ret et forslag under mødet (JSON fra js/meeting.js). Med Text rettes forslaget, før det bekræftes.</summary>
public class ConfirmSuggestionMeetingsViewModel
{
    [StringLength(1000, ErrorMessage = "Teksten må højst være {1} tegn.")]
    [Display(Name = "Tekst")]
    public string? Text { get; set; }

    [StringLength(200, ErrorMessage = "Den ansvarlige må højst være {1} tegn.")]
    [Display(Name = "Ansvarlig")]
    public string? Assignee { get; set; }

    [Display(Name = "Frist")]
    public DateOnly? DueDate { get; set; }
}
