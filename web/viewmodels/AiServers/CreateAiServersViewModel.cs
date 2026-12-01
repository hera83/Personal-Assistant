using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.AiServers;

public class CreateAiServersViewModel
{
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

    [StringLength(1000, ErrorMessage = "API-nøglen må højst være {1} tegn.")]
    [DataType(DataType.Password)]
    [Display(Name = "API-nøgle (valgfri)")]
    public string? ApiKey { get; set; }

    [Range(5, 3600, ErrorMessage = "Timeout skal være mellem {1} og {2} sekunder.")]
    [Display(Name = "Timeout i sekunder")]
    public int RequestTimeoutSeconds { get; set; } = 120;

    [Display(Name = "Aktiv")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Tillad modeladministration")]
    public bool AllowModelManagement { get; set; }

    /// <summary>Hvilken knap der blev trykket: "detect", "use:&lt;nr&gt;" eller tom (Gem).</summary>
    public string? Command { get; set; }

    /// <summary>Forslagene fra Find automatisk. De sendes med tilbage i skjulte felter, så et andet forslag kan vælges.</summary>
    public List<DetectedServerViewModel> Suggestions { get; set; } = [];

    public bool Detected { get; set; }

    /// <summary>Nøglen sendes aldrig tilbage til browseren og skal skrives igen, før serveren gemmes.</summary>
    public bool ApiKeyMustBeRetyped { get; set; }

    public List<SelectListItem> ServerTypes { get; set; } = [];

    /// <summary>Servertyperne uden adresse, kommasepareret (data-attribut til js/ai-server-form.js, der skjuler adressen og nøglen).</summary>
    public string AddresslessTypes { get; set; } = string.Empty;
}
