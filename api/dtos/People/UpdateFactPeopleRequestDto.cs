using System.ComponentModel.DataAnnotations;

namespace api.Dtos.People;

public class UpdateFactPeopleRequestDto
{
    [Required(ErrorMessage = "Skriv oplysningen.")]
    [StringLength(1000, ErrorMessage = "En oplysning må højst være {1} tegn.")]
    public string Text { get; set; } = string.Empty;
}
