namespace web.Services.AssistantApi.Dtos.Settings;

/// <summary>PUT Settings/Update. Alle felter sendes, også dem, siden ikke viser.</summary>
public class UpdateSettingsRequestDto
{
    public string AssistantName { get; set; } = string.Empty;
    public string? WakeWord { get; set; }
    public string Soul { get; set; } = string.Empty;
    public bool SaveConversationHistory { get; set; }
    public bool LearningAndMemory { get; set; }
    public bool UseDocumentsInAnswers { get; set; }
    public string Theme { get; set; } = SettingsThemes.System;

    /// <summary>Den valgte stemme, eller null for stemmen til rollen Tale ud.</summary>
    public string? Voice { get; set; }

    /// <summary>Talehastigheden, hvor 1 er normal.</summary>
    public double SpeechRate { get; set; } = 1.0;

    /// <summary>Always, Ask eller Never.</summary>
    public string RetranscribeMode { get; set; } = SettingsRetranscribeModes.Always;

    /// <summary>Forslag under møder: 0 (slået fra), 1, 2, 5 eller 10 minutter (step 17).</summary>
    public int LiveSuggestionMinutes { get; set; } = 2;
}
