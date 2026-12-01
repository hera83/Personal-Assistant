using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.Deliverables;

/// <summary>Formularen Lav leverance på mødets side: typen, mappen og ønsker.</summary>
public class CreateDeliverablesViewModel
{
    public Guid MeetingId { get; set; }

    [Required(ErrorMessage = "Vælg, hvad der skal laves.")]
    [Display(Name = "Leverance")]
    public string Kind { get; set; } = "ProjectPlan";

    /// <summary>Mappen, filen gemmes i. Tom = mødets mappe.</summary>
    [Display(Name = "Gem i")]
    public Guid? FolderId { get; set; }

    [StringLength(2000, ErrorMessage = "Ønskerne må højst være {1} tegn.")]
    [Display(Name = "Ønsker (valgfrit)")]
    public string? Instructions { get; set; }

    public List<SelectListItem> KindOptions { get; set; } = [];
    public List<SelectListItem> FolderOptions { get; set; } = [];
}
