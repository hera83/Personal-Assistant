using System.ComponentModel.DataAnnotations;

namespace api.Dtos.People;

public class AddFactPeopleRequestDto
{
    /// <summary>Oplysningen, fx "Har diabetes og en Dexcom-sensor" eller "Dexcom familiemedlem-id: 1234".</summary>
    [Required(ErrorMessage = "Skriv oplysningen.")]
    [StringLength(1000, ErrorMessage = "En oplysning må højst være {1} tegn.")]
    public string Text { get; set; } = string.Empty;
}
