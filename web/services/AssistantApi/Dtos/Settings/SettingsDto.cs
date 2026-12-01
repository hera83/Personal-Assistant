namespace web.Services.AssistantApi.Dtos.Settings;

/// <summary>Svaret fra GET Settings/Get og PUT Settings/Update.</summary>
public class SettingsDto
{
    public string AssistantName { get; set; } = string.Empty;

    /// <summary>Aktiveringsordet, eller null, når det er det samme som navnet.</summary>
    public string? WakeWord { get; set; }

    public string Soul { get; set; } = string.Empty;
    public string DefaultSoul { get; set; } = string.Empty;
    public bool SaveConversationHistory { get; set; }
    public bool LearningAndMemory { get; set; }
    public bool UseDocumentsInAnswers { get; set; }

    /// <summary>System, Light eller Dark (SettingsThemes).</summary>
    public string Theme { get; set; } = string.Empty;

    /// <summary>Den stemme, brugeren har valgt, eller null for stemmen til rollen Tale ud.</summary>
    public string? Voice { get; set; }

    /// <summary>Talehastigheden, hvor 1 er normal (0,7-1,5).</summary>
    public double SpeechRate { get; set; }

    /// <summary>Transskribér igen efter møder: Always, Ask eller Never (step 16).</summary>
    public string RetranscribeMode { get; set; } = string.Empty;

    /// <summary>Rollen Transskription har en model. Ellers virker Transskribér igen som Never.</summary>
    public bool TranscriptionAvailable { get; set; }

    /// <summary>Forslag under møder hvert så mange minutter, 0 = slået fra (step 17). null fra et api uden feltet: standarden.</summary>
    public int? LiveSuggestionMinutes { get; set; }

    /// <summary>Stemmerne, brugeren kan vælge (de aktiverede stemmer på serveren til rollen Tale ud).</summary>
    public List<string> Voices { get; set; } = [];

    /// <summary>Stemmen til rollen Tale ud, eller null, når tale ud ikke er sat op.</summary>
    public string? DefaultVoice { get; set; }

    public AvatarDto? Avatar { get; set; }

    /// <summary>Hvornår brugeren sidst gemte, eller null, når standardindstillingerne bruges.</summary>
    public DateTime? UpdatedAt { get; set; }
}
