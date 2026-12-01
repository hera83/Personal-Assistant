using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.Settings;

/// <summary>Fanen Generelt: assistentens navn, aktiveringsord, stemme, talehastighed, billede og tema.</summary>
public class IndexSettingsViewModel
{
    [Required(ErrorMessage = "Skriv assistentens navn.")]
    [StringLength(50, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Assistentens navn")]
    public string AssistantName { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Aktiveringsordet må højst være {1} tegn.")]
    [Display(Name = "Aktiveringsord")]
    public string? WakeWord { get; set; }

    /// <summary>Den valgte stemme, eller tom for standarden (stemmen til rollen Tale ud).</summary>
    [StringLength(300, ErrorMessage = "Stemmens navn må højst være {1} tegn.")]
    [Display(Name = "Stemme")]
    public string? Voice { get; set; }

    /// <summary>Talehastigheden i procent af normal (100). Procent, så tallet ikke afhænger af decimaltegnet.</summary>
    [Range(SettingsViewModelMapper.MinSpeechRatePercent, SettingsViewModelMapper.MaxSpeechRatePercent, ErrorMessage = "Vælg en talehastighed.")]
    [Display(Name = "Talehastighed")]
    public int SpeechRatePercent { get; set; } = 100;

    /// <summary>Transskribér igen efter møder: Always, Ask eller Never (step 16).</summary>
    [Required(ErrorMessage = "Vælg, om møder skal transskriberes igen.")]
    [Display(Name = "Transskribér igen efter møder")]
    public string RetranscribeMode { get; set; } = "Always";

    /// <summary>Rollen Transskription har en model, så valget betyder noget.</summary>
    public bool TranscriptionAvailable { get; set; }

    public List<SelectListItem> RetranscribeOptions { get; set; } = [];

    /// <summary>Forslag til beslutninger og opgaver under møder hvert så mange minutter, 0 = slået fra (step 17).</summary>
    [AllowedValues(0, 1, 2, 5, 10, ErrorMessage = "Vælg, hvor ofte der skal komme forslag under møder.")]
    [Display(Name = "Forslag under møder")]
    public int LiveSuggestionMinutes { get; set; } = SettingsViewModelMapper.DefaultLiveSuggestionMinutes;

    public List<SelectListItem> LiveSuggestionOptions { get; set; } = [];

    [Required(ErrorMessage = "Vælg et tema.")]
    [Display(Name = "Tema")]
    public string Theme { get; set; } = string.Empty;

    /// <summary>Det gemte tema, som Nulstil ændringer går tilbage til (data-attribut til js/settings.js).</summary>
    public string SavedTheme { get; set; } = string.Empty;

    /// <summary>Adressen til billedet med version, eller null, når der ikke er et.</summary>
    public string? AvatarUrl { get; set; }

    public string? AvatarText { get; set; }
    public string? SavedText { get; set; }
    public string? Message { get; set; }
    public string? Error { get; set; }

    public List<ThemeOptionViewModel> ThemeOptions { get; set; } = [];

    /// <summary>Stemmerne at vælge imellem, først standarden. Tom, når tale ud ikke er sat op.</summary>
    public List<SelectListItem> VoiceOptions { get; set; } = [];

    public List<SelectListItem> SpeechRateOptions { get; set; } = [];
}
