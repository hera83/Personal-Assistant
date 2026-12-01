using api.Data.Models;

namespace api.Repositories.UserSettings.Dtos;

/// <summary>En brugers indstillinger. UpdatedAt er null, når brugeren ikke har gemt nogen endnu, og så er det standardværdierne.</summary>
public class UserSettingDto
{
    public Guid UserId { get; set; }
    public string AssistantName { get; set; } = string.Empty;

    /// <summary>null betyder samme som navnet.</summary>
    public string? WakeWord { get; set; }

    public string Soul { get; set; } = string.Empty;
    public bool SaveConversationHistory { get; set; }
    public bool LearningAndMemory { get; set; }
    public bool UseDocumentsInAnswers { get; set; }
    public AppTheme Theme { get; set; }

    /// <summary>Stemmen til oplæsning: en aktiveret stemme på serveren til rollen Tale ud. null = rollens stemme.</summary>
    public string? Voice { get; set; }

    /// <summary>Talehastigheden, hvor 1 er normal.</summary>
    public double SpeechRate { get; set; } = UserSettingDefaults.SpeechRate;
    public RetranscribeMode RetranscribeMode { get; set; } = UserSettingDefaults.RetranscribeMode;

    /// <summary>Forslag under møder hvert så mange minutter, 0 = slået fra (step 17).</summary>
    public int LiveSuggestionMinutes { get; set; } = UserSettingDefaults.LiveSuggestionMinutes;

    public DateTime? UpdatedAt { get; set; }
}
