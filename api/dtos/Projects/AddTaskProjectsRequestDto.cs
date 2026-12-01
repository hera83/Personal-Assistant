using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Projects;

public class AddTaskProjectsRequestDto
{
    [Required(ErrorMessage = "Skriv opgaven.")]
    [StringLength(1000, ErrorMessage = "Opgaven må højst være {1} tegn.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "Den ansvarlige må højst være {1} tegn.")]
    public string? Assignee { get; set; }

    public DateOnly? DueDate { get; set; }
}
