using System.ComponentModel.DataAnnotations;
using api.Managers.ReadAloud;

namespace api.Dtos.ReadAloud;

public class SpeakReadAloudRequestDto
{
    /// <summary>Teksten, der skal læses op. Markdown er tilladt.</summary>
    [Required(ErrorMessage = "Skriv en tekst.")]
    [StringLength(ReadAloudManager.MaxPreviewLength, ErrorMessage = "Teksten må højst være {1} tegn.")]
    public string Text { get; set; } = string.Empty;
}
