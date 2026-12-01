using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.ModelRoles;

/// <summary>Én rolle i formularen. Rollens nøgle sendes med i et skjult felt.</summary>
public class RoleFormViewModel
{
    public string Role { get; set; } = string.Empty;

    [Display(Name = "Model")]
    public Guid? AiServerModelId { get; set; }

    [Range(512, 10_000_000, ErrorMessage = "Kontekstvinduet skal være mellem {1} og {2} tokens.")]
    [Display(Name = "Kontekstvindue (tokens)")]
    public int? ContextLength { get; set; }

    [Display(Name = "Hold indlæst")]
    public string? KeepAlive { get; set; }

    // Kun til visning. Fyldes igen, når formularen vises igen.
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<SelectListItem> ModelOptions { get; set; } = [];
    public List<SelectListItem> KeepAliveOptions { get; set; } = [];
    public string? ServerName { get; set; }
    public int? MaxContextLength { get; set; }
    public int? ModelMaxContextLength { get; set; }
    public bool FixedContext { get; set; }

    /// <summary>Falsk for roller uden kontekstvindue (Tale ud): feltet vises ikke, og der sendes 0.</summary>
    public bool UsesContextWindow { get; set; } = true;
    public string StatusLabel { get; set; } = string.Empty;
    public string BadgeClass { get; set; } = string.Empty;
    public List<string> Warnings { get; set; } = [];
    public List<string> Errors { get; set; } = [];
}
