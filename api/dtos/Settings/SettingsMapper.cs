using System.Globalization;
using api.Data.Models;
using api.Managers.Settings.Dtos;
using api.Repositories.Avatars.Dtos;
using api.Repositories.UserSettings;
using api.Repositories.UserSettings.Dtos;

namespace api.Dtos.Settings;

public static class SettingsMapper
{
    public static GetSettingsResponseDto ToGetSettingsResponseDto(this SettingsDto settings) => Fill(new GetSettingsResponseDto(), settings);

    public static UpdateSettingsResponseDto ToUpdateSettingsResponseDto(this SettingsDto settings) => Fill(new UpdateSettingsResponseDto(), settings);

    public static UploadAvatarSettingsResponseDto ToUploadAvatarSettingsResponseDto(this AvatarDto avatar) => Fill(new UploadAvatarSettingsResponseDto(), avatar);

    public static SaveUserSettingDto ToSaveUserSettingDto(this UpdateSettingsRequestDto request) => new()
    {
        AssistantName = request.AssistantName,
        WakeWord = request.WakeWord,
        Soul = request.Soul,
        SaveConversationHistory = request.SaveConversationHistory,
        LearningAndMemory = request.LearningAndMemory,
        UseDocumentsInAnswers = request.UseDocumentsInAnswers,
        Theme = Enum.Parse<AppTheme>(request.Theme),
        Voice = request.Voice,
        SpeechRate = request.SpeechRate,
        RetranscribeMode = Enum.Parse<RetranscribeMode>(request.RetranscribeMode),
        LiveSuggestionMinutes = request.LiveSuggestionMinutes
    };

    /// <summary>Versionen i billedets adresse: tidspunktet for seneste upload.</summary>
    public static string AvatarVersion(DateTime updatedAt) => updatedAt.Ticks.ToString(CultureInfo.InvariantCulture);

    private static T Fill<T>(T dto, SettingsDto settings) where T : SettingsItemDto
    {
        var s = settings.Settings;
        dto.AssistantName = s.AssistantName;
        dto.WakeWord = s.WakeWord;
        dto.Soul = s.Soul;
        dto.DefaultSoul = UserSettingDefaults.Soul;
        dto.SaveConversationHistory = s.SaveConversationHistory;
        dto.LearningAndMemory = s.LearningAndMemory;
        dto.UseDocumentsInAnswers = s.UseDocumentsInAnswers;
        dto.Theme = s.Theme.ToString();
        dto.Voice = s.Voice;
        dto.SpeechRate = s.SpeechRate;
        dto.RetranscribeMode = s.RetranscribeMode.ToString();
        dto.LiveSuggestionMinutes = s.LiveSuggestionMinutes;
        dto.TranscriptionAvailable = settings.TranscriptionAvailable;
        dto.Voices = settings.Voices;
        dto.DefaultVoice = settings.DefaultVoice;
        dto.Avatar = settings.Avatar is null ? null : Fill(new AvatarItemDto(), settings.Avatar);
        dto.UpdatedAt = s.UpdatedAt;
        return dto;
    }

    private static T Fill<T>(T dto, AvatarDto avatar) where T : AvatarItemDto
    {
        dto.Version = AvatarVersion(avatar.UpdatedAt);
        dto.OriginalFileName = avatar.OriginalFileName;
        dto.ContentType = avatar.ContentType;
        dto.SizeBytes = avatar.SizeBytes;
        dto.UpdatedAt = avatar.UpdatedAt;
        return dto;
    }
}
