using System.ComponentModel.DataAnnotations;

namespace api.Dtos.SpeechAbbreviations;

public class UpdateSpeechAbbreviationsRequestDto
{
    /// <summary>Forkortelsen. Mellemrum fjernes ("f. eks." gemmes som "f.eks."). Kun store bogstaver ("EU") passer kun med store bogstaver.</summary>
    [Required(ErrorMessage = "Skriv forkortelsen.")]
    [StringLength(50, ErrorMessage = "Forkortelsen må højst være {1} tegn.")]
    [RegularExpression(SpeechAbbreviationsMapper.AbbreviationPattern, ErrorMessage = SpeechAbbreviationsMapper.AbbreviationMessage)]
    public string Abbreviation { get; set; } = string.Empty;

    /// <summary>Det, der skal siges i stedet.</summary>
    [Required(ErrorMessage = "Skriv det, der skal siges i stedet.")]
    [StringLength(200, ErrorMessage = "Teksten må højst være {1} tegn.")]
    public string Expansion { get; set; } = string.Empty;
}
