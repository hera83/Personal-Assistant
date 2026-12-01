using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Projects;

public class UpdateNoteProjectsRequestDto
{
    [Required(ErrorMessage = "Skriv noten.")]
    [StringLength(4000, ErrorMessage = "Noten må højst være {1} tegn.")]
    public string Text { get; set; } = string.Empty;
}
