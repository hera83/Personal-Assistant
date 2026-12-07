using System.ComponentModel.DataAnnotations;

namespace api.Dtos.People;

public class AddRelationPeopleRequestDto
{
    /// <summary>Den anden person i registret.</summary>
    [Required(ErrorMessage = "Vælg personen.")]
    public Guid? OtherPersonId { get; set; }

    /// <summary>Hvad den anden person er for personen, fx Parent, når den anden er personens far eller mor.</summary>
    [Required(ErrorMessage = "Vælg relationen.")]
    [AllowedValues("Spouse", "Partner", "Child", "Parent", "Sibling", "Grandchild", "Grandparent", "Friend", "Colleague", "Other",
        ErrorMessage = "Type skal være Spouse, Partner, Child, Parent, Sibling, Grandchild, Grandparent, Friend, Colleague eller Other.")]
    public string Type { get; set; } = string.Empty;

    /// <summary>Betegnelsen, når Type er Other, fx "nabo".</summary>
    [StringLength(50, ErrorMessage = "Betegnelsen må højst være {1} tegn.")]
    public string? Label { get; set; }
}
