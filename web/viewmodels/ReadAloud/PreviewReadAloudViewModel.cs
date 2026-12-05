using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.ReadAloud;

/// <summary>Prøv oplæsningen: teksten og, efter Vis, sætningerne, som de læses op.</summary>
public class PreviewReadAloudViewModel
{
    public const int MaxLength = 2000;

    [Required(ErrorMessage = "Skriv en tekst, du vil høre.")]
    [StringLength(MaxLength, ErrorMessage = "Teksten må højst være {1} tegn.")]
    [Display(Name = "Tekst")]
    public string Text { get; set; } = string.Empty;

    /// <summary>null, før der er klikket på Vis. Tom, når der intet er at læse op.</summary>
    public List<PreviewSentenceViewModel>? Sentences { get; set; }
}
