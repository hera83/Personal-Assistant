using System.ComponentModel.DataAnnotations;

namespace api.Dtos.People;

public class AddFactPeopleRequestDto
{
    /// <summary>Oplysningen, fx "Spiller håndbold om tirsdagen" eller "Medlemsnummer i klubben: 1234".</summary>
    [Required(ErrorMessage = "Skriv oplysningen.")]
    [StringLength(1000, ErrorMessage = "En oplysning må højst være {1} tegn.")]
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// Fact (en oplysning, standard) eller Technical (en teknisk note til assistenten, fx et id i en MCP-server og hvilke funktioner der giver hvad,
    /// step 78). Højst 200 oplysninger og 50 tekniske noter pr. person.
    /// </summary>
    [AllowedValues("Fact", "Technical", ErrorMessage = "Kind skal være Fact eller Technical.")]
    public string Kind { get; set; } = "Fact";
}
