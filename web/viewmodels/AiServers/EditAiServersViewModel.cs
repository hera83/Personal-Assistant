using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.AiServers;

public class EditAiServersViewModel
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Skriv et navn.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Navn")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vælg en servertype.")]
    [Display(Name = "Servertype")]
    public string ServerType { get; set; } = string.Empty;

    /// <summary>Kræves for alle typer undtagen dem, der er bygget ind i api (tjekkes i controlleren, fordi det afhænger af typen).</summary>
    [StringLength(500, ErrorMessage = "Adressen må højst være {1} tegn.")]
    [Display(Name = "Adresse")]
    public string? BaseUrl { get; set; }

    /// <summary>Er der en gemt nøgle? Selve nøglen vises aldrig (connections.md regel 3).</summary>
    public bool HasApiKey { get; set; }

    [StringLength(1000, ErrorMessage = "API-nøglen må højst være {1} tegn.")]
    [DataType(DataType.Password)]
    [Display(Name = "Ny API-nøgle")]
    public string? NewApiKey { get; set; }

    [Display(Name = "Ryd den gemte API-nøgle")]
    public bool ClearApiKey { get; set; }

    [Range(5, 3600, ErrorMessage = "Timeout skal være mellem {1} og {2} sekunder.")]
    [Display(Name = "Timeout i sekunder")]
    public int RequestTimeoutSeconds { get; set; } = 120;

    [Display(Name = "Aktiv")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Tillad modeladministration")]
    public bool AllowModelManagement { get; set; }

    // Kun til visning. Fyldes igen, når formularen vises igen.
    public string TypeDisplayName { get; set; } = string.Empty;
    public ServerStatusViewModel Status { get; set; } = new();
    public List<SelectListItem> ServerTypes { get; set; } = [];

    /// <summary>Servertyperne uden adresse, kommasepareret (data-attribut til js/ai-server-form.js, der skjuler adressen og nøglen).</summary>
    public string AddresslessTypes { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string? Error { get; set; }
}
