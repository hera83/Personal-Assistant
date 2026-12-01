using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.Functions;

/// <summary>Et værktøj på siden Funktioner. Name, Mode og DisabledForAll sendes med formularen.</summary>
public class FunctionItemViewModel
{
    [Required]
    public string Name { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>"Fra Home Assistant" for værktøjer fra en ekstern MCP-server, ellers null.</summary>
    public string? SourceText { get; set; }

    /// <summary>"Læser" eller "Ændrer, sletter eller sender".</summary>
    public string EffectText { get; set; } = string.Empty;

    public bool Changes { get; set; }

    [Required(ErrorMessage = "Vælg en tilladelse.")]
    [AllowedValues("Allow", "Ask", "Off", ErrorMessage = "Vælg Tillad automatisk, Spørg altid eller Slået fra.")]
    [Display(Name = "Tilladelse")]
    public string Mode { get; set; } = string.Empty;

    [Display(Name = "Slået fra for alle")]
    public bool DisabledForAll { get; set; }

    /// <summary>Standarden, fx "Standard: Tillad automatisk".</summary>
    public string DefaultText { get; set; } = string.Empty;

    public List<SelectListItem> ModeOptions { get; set; } = [];

    /// <summary>Spørger altid, fordi værktøjet sender eller sletter noget uden for appen (step 20). Tillad automatisk kan ikke vælges.</summary>
    public bool AlwaysConfirm { get; set; }
}
