using System.ComponentModel.DataAnnotations;

namespace api.Dtos.People;

public class UpdatePeopleRequestDto
{
    [Required(ErrorMessage = "Skriv personens navn.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Kaldenavne. Et element må have flere adskilt af komma. Højst 500 tegn tilsammen.</summary>
    public List<string> Aliases { get; set; } = [];

    [AllowedValues("Female", "Male", "Unknown", ErrorMessage = "Gender skal være Female, Male eller Unknown.")]
    public string Gender { get; set; } = "Unknown";

    /// <summary>Fødselsdatoen (yyyy-MM-dd). Ikke i fremtiden og ikke før 1900.</summary>
    public DateOnly? BirthDate { get; set; }

    /// <summary>Det er brugeren selv. Fjernes fra den person, der var det før.</summary>
    public bool IsSelf { get; set; }
}
