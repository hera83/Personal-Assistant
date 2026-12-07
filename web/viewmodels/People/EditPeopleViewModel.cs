using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.People;

/// <summary>Ret en person: navn, kaldenavne, køn, fødselsdato og Det er mig.</summary>
public class EditPeopleViewModel
{
    public Guid Id { get; set; }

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

    public List<SelectListItem> GenderOptions { get; set; } = [];
}
