namespace api.Data.Models;

/// <summary>
/// En brugers indstillinger: assistentens navn og aktiveringsord, personligheden (Soul), privatlivsvalgene og temaet.
/// Én række pr. bruger, som oprettes, første gang brugeren gemmer. Indtil da gælder standardværdierne (UserSettingDefaults).
/// </summary>
public class UserSetting : EntityBase
{
    public Guid UserId { get; set; }

    public string AssistantName { get; set; } = string.Empty;

    /// <summary>Ordet, der vækker assistenten (step 12). null betyder samme som navnet.</summary>
    public string? WakeWord { get; set; }

    /// <summary>Personligheden i Markdown. Den kommer i systembeskeden efter navnet og ændres kun af brugeren.</summary>
    public string Soul { get; set; } = string.Empty;

    /// <summary>Gem samtalehistorik (bruges fra step 13).</summary>
    public bool SaveConversationHistory { get; set; } = true;

    /// <summary>Læring og hukommelse (bruges fra step 13).</summary>
    public bool LearningAndMemory { get; set; } = true;

    /// <summary>Brug af dokumenter i svar (bruges fra step 14).</summary>
    public bool UseDocumentsInAnswers { get; set; } = true;

    public AppTheme Theme { get; set; }

    /// <summary>Stemmen, svarene læses op med: en aktiveret stemme på serveren til rollen Tale ud. null = rollens stemme (step 12).</summary>
    public string? Voice { get; set; }

    /// <summary>Talehastigheden, hvor 1 er normal (0,7-1,5).</summary>
    public double SpeechRate { get; set; } = 1.0;

    /// <summary>Transskribér igen efter møder (step 16): altid, spørg eller aldrig. Virker kun med en model i rollen Transskription.</summary>
    public RetranscribeMode RetranscribeMode { get; set; } = RetranscribeMode.Always;

    /// <summary>Forslag til beslutninger og opgaver under møder (step 17): hvert så mange minutter, 0 = slået fra.</summary>
    public int LiveSuggestionMinutes { get; set; } = 2;
}
