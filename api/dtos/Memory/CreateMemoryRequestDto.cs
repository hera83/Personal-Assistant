using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Memory;

public class CreateMemoryRequestDto
{
    [Required]
    [AllowedValues("People", "Projects", "Preferences", "Other", ErrorMessage = "Category skal være People, Projects, Preferences eller Other.")]
    public string Category { get; set; } = "Other";

    [Required(ErrorMessage = "Skriv, hvad assistenten skal huske.")]
    [StringLength(500, ErrorMessage = "Teksten må højst være {1} tegn.")]
    public string Text { get; set; } = string.Empty;
}
