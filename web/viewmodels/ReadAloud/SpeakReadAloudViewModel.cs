using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.ReadAloud;

/// <summary>Lyt (JSON fra js/read-aloud-settings.js): teksten, der skal læses op.</summary>
public class SpeakReadAloudViewModel
{
    [Required(ErrorMessage = "Skriv en tekst, du vil høre.")]
    [StringLength(PreviewReadAloudViewModel.MaxLength, ErrorMessage = "Teksten må højst være {1} tegn.")]
    public string Text { get; set; } = string.Empty;
}
