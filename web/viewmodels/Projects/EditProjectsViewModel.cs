using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.Projects;

/// <summary>Ret projektet. Omdøbes det, omdøbes projektets mappe også.</summary>
public class EditProjectsViewModel
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Skriv projektets navn.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Navn")]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Beskrivelsen må højst være {1} tegn.")]
    [Display(Name = "Beskrivelse (valgfri)")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Vælg en status.")]
    [Display(Name = "Status")]
    public string Status { get; set; } = ProjectsViewModelMapper.Active;

    [StringLength(400, ErrorMessage = "Tags må højst fylde {1} tegn.")]
    [Display(Name = "Tags (valgfrit)")]
    public string? Tags { get; set; }

    /// <summary>Aktivt, På pause og Afsluttet (fyldes af controlleren).</summary>
    public List<SelectListItem> StatusOptions { get; set; } = [];

    /// <summary>Projektets mappe, fx "Projekter/Kundeportal", eller null.</summary>
    public string? FolderPath { get; set; }
}
