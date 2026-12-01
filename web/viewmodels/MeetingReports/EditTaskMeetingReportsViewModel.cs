using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.MeetingReports;

/// <summary>Ret en opgave.</summary>
public class EditTaskMeetingReportsViewModel
{
    public Guid MeetingId { get; set; }
    public Guid TaskId { get; set; }
    public string MeetingTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv opgaven.")]
    [StringLength(1000, ErrorMessage = "Opgaven må højst være {1} tegn.")]
    [Display(Name = "Opgave")]
    public string Title { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "Den ansvarlige må højst være {1} tegn.")]
    [Display(Name = "Ansvarlig (valgfrit)")]
    public string? Assignee { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Frist (valgfrit)")]
    public DateOnly? DueDate { get; set; }

    [Display(Name = "Oprindelse")]
    public string Origin { get; set; } = "Decided";

    public List<string> Participants { get; set; } = [];
    public List<SelectListItem> OriginOptions { get; set; } = [];
}
