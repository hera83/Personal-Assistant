using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.MeetingReports;

/// <summary>Ret resuméet og hovedpunkterne (ét pr. linje).</summary>
public class EditSummaryMeetingReportsViewModel
{
    public Guid MeetingId { get; set; }
    public string MeetingTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv et resumé.")]
    [StringLength(4000, ErrorMessage = "Resuméet må højst være {1} tegn.")]
    [Display(Name = "Resumé")]
    public string Summary { get; set; } = string.Empty;

    [StringLength(11000, ErrorMessage = "Hovedpunkterne er for lange.")]
    [Display(Name = "Hovedpunkter (ét pr. linje, højst 10)")]
    public string? KeyPoints { get; set; }
}
