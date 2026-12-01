using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Projects;

/// <summary>Ny note på fanen Noter.</summary>
public class AddNoteProjectsViewModel
{
    [Required(ErrorMessage = "Skriv noten.")]
    [StringLength(4000, ErrorMessage = "Noten må højst være {1} tegn.")]
    [Display(Name = "Ny note")]
    public string Text { get; set; } = string.Empty;
}
