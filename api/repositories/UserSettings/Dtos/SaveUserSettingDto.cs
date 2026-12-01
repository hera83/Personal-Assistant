using api.Data.Models;

namespace api.Repositories.UserSettings.Dtos;

public class SaveUserSettingDto
{
    public string AssistantName { get; set; } = string.Empty;
    public string? WakeWord { get; set; }
    public string Soul { get; set; } = string.Empty;
    public bool SaveConversationHistory { get; set; }
    public bool LearningAndMemory { get; set; }
    public bool UseDocumentsInAnswers { get; set; }
    public AppTheme Theme { get; set; }
    public string? Voice { get; set; }
    public double SpeechRate { get; set; } = UserSettingDefaults.SpeechRate;
    public RetranscribeMode RetranscribeMode { get; set; } = UserSettingDefaults.RetranscribeMode;
    public int LiveSuggestionMinutes { get; set; } = UserSettingDefaults.LiveSuggestionMinutes;
}
