using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.Meetings;

public class EditMeetingsViewModel
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Skriv mødets titel.")]
    [StringLength(200, ErrorMessage = "Titlen må højst være {1} tegn.")]
    [Display(Name = "Mødetitel")]
    public string Title { get; set; } = string.Empty;

    [StringLength(10_000, ErrorMessage = "Listen over deltagere er for lang.")]
    [Display(Name = "Deltagere")]
    public string? Participants { get; set; }

    /// <summary>Projektet, mødet hører til (step 18), eller null.</summary>
    [Display(Name = "Projekt (valgfrit)")]
    public Guid? ProjectId { get; set; }

    /// <summary>Intet projekt og projekterne (fyldes af controlleren).</summary>
    public List<SelectListItem> ProjectOptions { get; set; } = [];
}
