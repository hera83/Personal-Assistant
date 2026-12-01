namespace api.Dtos.Settings;

/// <summary>Brugerens indstillinger i svarene.</summary>
public class SettingsItemDto
{
    public string AssistantName { get; set; } = string.Empty;

    /// <summary>Aktiveringsordet, eller null, når det er det samme som navnet.</summary>
    public string? WakeWord { get; set; }

    /// <summary>Personligheden i Markdown.</summary>
    public string Soul { get; set; } = string.Empty;

    /// <summary>Standard-Soul'en, som brugeren kan gå tilbage til.</summary>
    public string DefaultSoul { get; set; } = string.Empty;

    public bool SaveConversationHistory { get; set; }
    public bool LearningAndMemory { get; set; }
    public bool UseDocumentsInAnswers { get; set; }

    /// <summary>System, Light eller Dark.</summary>
    public string Theme { get; set; } = string.Empty;

    /// <summary>Den stemme, brugeren har valgt, eller null for rollen Tale ud's stemme.</summary>
    public string? Voice { get; set; }

    /// <summary>Talehastigheden, hvor 1 er normal.</summary>
    public double SpeechRate { get; set; }

    /// <summary>Transskribér igen efter møder: Always, Ask eller Never (step 16).</summary>
    public string RetranscribeMode { get; set; } = string.Empty;

    /// <summary>Forslag til beslutninger og opgaver under møder hvert så mange minutter, 0 = slået fra (step 17).</summary>
    public int LiveSuggestionMinutes { get; set; }

    /// <summary>Rollen Transskription har en model. Ellers virker Transskribér igen som Never.</summary>
    public bool TranscriptionAvailable { get; set; }

    /// <summary>Stemmerne, der kan vælges (de aktiverede stemmer på serveren til rollen Tale ud).</summary>
    public List<string> Voices { get; set; } = [];

    /// <summary>Rollen Tale ud's stemme, eller null, når tale ud ikke er sat op.</summary>
    public string? DefaultVoice { get; set; }

    /// <summary>Assistentens billede, eller null.</summary>
    public AvatarItemDto? Avatar { get; set; }

    /// <summary>Hvornår brugeren sidst gemte, eller null, når standardindstillingerne bruges.</summary>
    public DateTime? UpdatedAt { get; set; }
}
