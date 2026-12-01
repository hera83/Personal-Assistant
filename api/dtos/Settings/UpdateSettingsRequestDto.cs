using System.ComponentModel.DataAnnotations;
using api.Repositories.UserSettings;

namespace api.Dtos.Settings;

/// <summary>Alle indstillingerne. Felter, der ikke sendes med, får standardværdien, så send altid hele sættet.</summary>
public class UpdateSettingsRequestDto
{
    [Required(ErrorMessage = "Skriv assistentens navn.")]
    [StringLength(50, ErrorMessage = "Navnet må højst være {1} tegn.")]
    public string AssistantName { get; set; } = string.Empty;

    /// <summary>Tomt eller det samme som navnet betyder, at aktiveringsordet følger navnet.</summary>
    [StringLength(50, ErrorMessage = "Aktiveringsordet må højst være {1} tegn.")]
    public string? WakeWord { get; set; }

    [Required(AllowEmptyStrings = true, ErrorMessage = "Soul mangler.")]
    [StringLength(8000, ErrorMessage = "Soul'en må højst være {1} tegn.")]
    public string Soul { get; set; } = string.Empty;

    public bool SaveConversationHistory { get; set; }
    public bool LearningAndMemory { get; set; }
    public bool UseDocumentsInAnswers { get; set; }

    [Required(ErrorMessage = "Vælg et tema.")]
    [AllowedValues("System", "Light", "Dark", ErrorMessage = "Temaet skal være System, Light eller Dark.")]
    public string Theme { get; set; } = "System";

    /// <summary>Stemmen til oplæsning: en af stemmerne i voices. Tom betyder rollen Tale ud's stemme.</summary>
    [StringLength(300, ErrorMessage = "Stemmens navn må højst være {1} tegn.")]
    public string? Voice { get; set; }

    /// <summary>Talehastigheden, hvor 1 er normal.</summary>
    [Range(UserSettingDefaults.MinSpeechRate, UserSettingDefaults.MaxSpeechRate, ErrorMessage = "Talehastigheden skal være mellem {1} og {2}.")]
    public double SpeechRate { get; set; } = UserSettingDefaults.SpeechRate;

    /// <summary>Transskribér igen efter møder (step 16): Always, Ask eller Never.</summary>
    [AllowedValues("Always", "Ask", "Never", ErrorMessage = "Transskribér igen skal være Always, Ask eller Never.")]
    public string RetranscribeMode { get; set; } = "Always";

    /// <summary>Forslag til beslutninger og opgaver under møder (step 17): hvert 1, 2, 5 eller 10 minutter, eller 0 for slået fra.</summary>
    [AllowedValues(0, 1, 2, 5, 10, ErrorMessage = "Forslag under møder skal være 0, 1, 2, 5 eller 10 minutter.")]
    public int LiveSuggestionMinutes { get; set; } = UserSettingDefaults.LiveSuggestionMinutes;
}
