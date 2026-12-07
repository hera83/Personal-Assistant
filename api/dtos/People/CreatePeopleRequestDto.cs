using System.ComponentModel.DataAnnotations;

namespace api.Dtos.People;

public class CreatePeopleRequestDto
{
    [Required(ErrorMessage = "Skriv personens navn.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Kaldenavne. Et element må have flere adskilt af komma ("Mols, Mollypige"). Højst 500 tegn tilsammen.</summary>
    public List<string> Aliases { get; set; } = [];

    [AllowedValues("Female", "Male", "Unknown", ErrorMessage = "Gender skal være Female, Male eller Unknown.")]
    public string Gender { get; set; } = "Unknown";

    /// <summary>Fødselsdatoen (yyyy-MM-dd). Ikke i fremtiden og ikke før 1900.</summary>
    public DateOnly? BirthDate { get; set; }

    /// <summary>Det er brugeren selv. Fjernes fra den person, der var det før.</summary>
    public bool IsSelf { get; set; }

    /// <summary>Hvad personen er for brugeren selv, fx Child. Kræver, at brugeren har markeret sig selv (409 ellers).</summary>
    [AllowedValues(null, "Spouse", "Partner", "Child", "Parent", "Sibling", "Grandchild", "Grandparent", "Friend", "Colleague", "Other",
        ErrorMessage = "RelationToSelf skal være Spouse, Partner, Child, Parent, Sibling, Grandchild, Grandparent, Friend, Colleague eller Other.")]
    public string? RelationToSelf { get; set; }

    /// <summary>Betegnelsen, når RelationToSelf er Other, fx "nabo".</summary>
    [StringLength(50, ErrorMessage = "Betegnelsen må højst være {1} tegn.")]
    public string? RelationToSelfLabel { get; set; }

    /// <summary>De første oplysninger, én pr. element. Tomme springes over, og dubletter gemmes én gang.</summary>
    public List<string> Facts { get; set; } = [];
}
