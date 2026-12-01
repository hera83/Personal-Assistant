using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Projects;

public class CreateProjectsRequestDto
{
    [Required(ErrorMessage = "Skriv projektets navn.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Beskrivelsen må højst være {1} tegn.")]
    public string? Description { get; set; }

    /// <summary>Active (standard), OnHold eller Completed.</summary>
    [AllowedValues(null, "Active", "OnHold", "Completed", ErrorMessage = "Status skal være Active, OnHold eller Completed.")]
    public string? Status { get; set; }

    /// <summary>Højst 10 tags på højst 30 tegn.</summary>
    public List<string>? Tags { get; set; }
}
