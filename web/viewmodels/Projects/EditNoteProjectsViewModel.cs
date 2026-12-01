using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Projects;

/// <summary>Ret en note.</summary>
public class EditNoteProjectsViewModel
{
    public Guid Id { get; set; }
    public Guid NoteId { get; set; }
    public string ProjectName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv noten.")]
    [StringLength(4000, ErrorMessage = "Noten må højst være {1} tegn.")]
    [Display(Name = "Note")]
    public string Text { get; set; } = string.Empty;
}
