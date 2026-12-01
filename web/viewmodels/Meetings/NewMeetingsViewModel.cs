using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.Meetings;

public class NewMeetingsViewModel
{
    [Required(ErrorMessage = "Skriv mødets titel.")]
    [StringLength(200, ErrorMessage = "Titlen må højst være {1} tegn.")]
    [Display(Name = "Mødetitel")]
    public string Title { get; set; } = string.Empty;

    [StringLength(10_000, ErrorMessage = "Listen over deltagere er for lang.")]
    [Display(Name = "Deltagere")]
    public string? Participants { get; set; }

    [Range(typeof(bool), "true", "true", ErrorMessage = "Bekræft, at deltagerne er informeret om optagelsen, og at den gemmes, indtil den slettes.")]
    [Display(Name = "Deltagerne er informeret om, at mødet optages og skrives ned, og at optagelsen gemmes, indtil den slettes.")]
    public bool ConsentConfirmed { get; set; }

    /// <summary>Assistentens navn til forklaringen (fyldes af controlleren).</summary>
    public string AssistantName { get; set; } = string.Empty;

    /// <summary>Projektet, mødet hører til (step 18), eller null.</summary>
    [Display(Name = "Projekt (valgfrit)")]
    public Guid? ProjectId { get; set; }

    /// <summary>Intet projekt og projekterne (fyldes af controlleren).</summary>
    public List<SelectListItem> ProjectOptions { get; set; } = [];
}
