using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.People;

/// <summary>Tilføj relation på personens side: den valgte person er Type for personen.</summary>
public class AddRelationPeopleViewModel
{
    [Required(ErrorMessage = "Vælg en person.")]
    [Display(Name = "Person")]
    public Guid? OtherPersonId { get; set; }

    [Required(ErrorMessage = "Vælg, hvad personen er.")]
    [Display(Name = "Relation")]
    public string Type { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Betegnelsen må højst være {1} tegn.")]
    [Display(Name = "Betegnelse")]
    public string? Label { get; set; }
}
