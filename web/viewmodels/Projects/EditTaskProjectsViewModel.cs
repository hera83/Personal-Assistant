using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Projects;

/// <summary>Ret en af projektets opgaver. Oprindelsen (besluttet eller foreslået) beholdes.</summary>
public class EditTaskProjectsViewModel
{
    public Guid Id { get; set; }
    public Guid TaskId { get; set; }
    public string ProjectName { get; set; } = string.Empty;

    /// <summary>Mødet, opgaven kommer fra, eller null for projektets egne opgaver.</summary>
    public string? MeetingTitle { get; set; }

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

    /// <summary>Decided eller Suggested (skjult felt).</summary>
    public string Origin { get; set; } = "Decided";
}
