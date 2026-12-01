using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Assistant;

/// <summary>Navnet og Soul'en, som eksemplet bygges med. De behøver ikke være gemt.</summary>
public class PreviewPromptAssistantRequestDto
{
    [Required(ErrorMessage = "Skriv assistentens navn.")]
    [StringLength(50, ErrorMessage = "Navnet må højst være {1} tegn.")]
    public string AssistantName { get; set; } = string.Empty;

    [Required(AllowEmptyStrings = true, ErrorMessage = "Soul mangler.")]
    [StringLength(8000, ErrorMessage = "Soul'en må højst være {1} tegn.")]
    public string Soul { get; set; } = string.Empty;
}
