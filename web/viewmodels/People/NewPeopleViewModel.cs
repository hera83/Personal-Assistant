using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.People;

/// <summary>Ny person: navn, kaldenavne, køn, fødselsdato, Det er mig, hvem personen er for brugeren og de første oplysninger.</summary>
public class NewPeopleViewModel
{
    [Required(ErrorMessage = "Skriv personens navn.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Navn")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Kaldenavnene må højst være {1} tegn.")]
    [Display(Name = "Kaldenavne")]
    public string? Aliases { get; set; }

    [Required(ErrorMessage = "Vælg køn.")]
    [Display(Name = "Køn")]
    public string Gender { get; set; } = "Unknown";

    [DataType(DataType.Date)]
    [Display(Name = "Fødselsdato")]
    public DateOnly? BirthDate { get; set; }

    [Display(Name = "Det er mig")]
    public bool IsSelf { get; set; }

    [Display(Name = "Hvem er personen for dig?")]
    public string? RelationToSelf { get; set; }

    [StringLength(50, ErrorMessage = "Betegnelsen må højst være {1} tegn.")]
    [Display(Name = "Hvad er personen for dig?")]
    public string? RelationToSelfLabel { get; set; }

    [StringLength(20000, ErrorMessage = "Oplysningerne fylder for meget. Tilføj resten på personens side.")]
    [Display(Name = "Oplysninger")]
    public string? Facts { get; set; }

    /// <summary>Findes brugeren i registret? Ellers vises Hvem er personen for dig? ikke.</summary>
    public bool HasSelf { get; set; }

    public List<SelectListItem> GenderOptions { get; set; } = [];
    public List<SelectListItem> RelationOptions { get; set; } = [];
}
