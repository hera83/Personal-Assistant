using System.ComponentModel.DataAnnotations;
using api.Managers.ReadAloud;

namespace api.Dtos.ReadAloud;

public class PreviewReadAloudRequestDto
{
    /// <summary>Teksten, der skal prøves. Markdown er tilladt (overskrifter, lister og tabeller læses som i et dokument).</summary>
    [Required(ErrorMessage = "Skriv en tekst.")]
    [StringLength(ReadAloudManager.MaxPreviewLength, ErrorMessage = "Teksten må højst være {1} tegn.")]
    public string Text { get; set; } = string.Empty;
}
