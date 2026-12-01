using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.WebSearch;

/// <summary>Fanen Websøgning: søgetjenesten, dens status og formularen.</summary>
public class IndexWebSearchViewModel
{
    /// <summary>Er der gemt en søgetjeneste? Ellers viser siden, hvordan den sættes op.</summary>
    public bool HasProvider { get; set; }

    [Required(ErrorMessage = "Vælg en søgetjeneste.")]
    [Display(Name = "Søgetjeneste")]
    public string ProviderType { get; set; } = "SearXng";

    [Required(ErrorMessage = "Skriv adressen på søgetjenesten, fx http://server:8888.")]
    [StringLength(500, ErrorMessage = "Adressen må højst være {1} tegn.")]
    [Display(Name = "Adresse")]
    public string BaseUrl { get; set; } = string.Empty;

    public bool HasApiKey { get; set; }

    [StringLength(1000, ErrorMessage = "Nøglen må højst være {1} tegn.")]
    [DataType(DataType.Password)]
    [Display(Name = "API-nøgle (valgfri)")]
    public string? NewApiKey { get; set; }

    /// <summary>Nøglen sendes aldrig tilbage til browseren og skal skrives igen, når formularen vises igen med en fejl.</summary>
    public bool ApiKeyMustBeRetyped { get; set; }

    [Display(Name = "Ryd den gemte nøgle")]
    public bool ClearApiKey { get; set; }

    [Required(ErrorMessage = "Vælg et sprog.")]
    [RegularExpression("^(all|[a-z]{2}(-[A-Z]{2})?)$", ErrorMessage = "Sproget skal være en sprogkode som da eller en-US, eller all.")]
    [Display(Name = "Sprog")]
    public string Language { get; set; } = "da";

    [Required(ErrorMessage = "Vælg sikker søgning.")]
    [Display(Name = "Sikker søgning")]
    public string SafeSearch { get; set; } = "Moderate";

    [Range(5, 120, ErrorMessage = "Timeout skal være mellem {1} og {2} sekunder.")]
    [Display(Name = "Timeout i sekunder")]
    public int RequestTimeoutSeconds { get; set; } = 15;

    [Display(Name = "Aktiv")]
    public bool IsActive { get; set; } = true;

    public ProviderStatusViewModel Status { get; set; } = new();
    public List<SelectListItem> ProviderTypes { get; set; } = [];
    public List<SelectListItem> Languages { get; set; } = [];
    public List<SelectListItem> SafeSearchOptions { get; set; } = [];
    public string? Message { get; set; }
    public string? Error { get; set; }
}
