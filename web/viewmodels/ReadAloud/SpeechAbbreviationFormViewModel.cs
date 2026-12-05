using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.ReadAloud;

/// <summary>Felterne i Tilføj forkortelse og Ret forkortelse (views/ReadAloud/_Form.cshtml). Samme regler som i api.</summary>
public abstract class SpeechAbbreviationFormViewModel
{
    [Required(ErrorMessage = "Skriv forkortelsen.")]
    [StringLength(50, ErrorMessage = "Forkortelsen må højst være {1} tegn.")]
    [RegularExpression(@"^\s*[\p{L}\p{N}][\p{L}\p{N}./&'\s-]*$",
        ErrorMessage = "Forkortelsen skal starte med et bogstav eller et tal og må kun indeholde bogstaver, tal, punktum, skråstreg, &, apostrof og bindestreg.")]
    [Display(Name = "Forkortelse")]
    public string Abbreviation { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv det, der skal siges i stedet.")]
    [StringLength(200, ErrorMessage = "Teksten må højst være {1} tegn.")]
    [Display(Name = "Siges som")]
    public string Expansion { get; set; } = string.Empty;
}
