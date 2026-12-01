using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Projects;

/// <summary>Tilføj opgave på fanen Opgaver.</summary>
public class AddTaskProjectsViewModel
{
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
}
