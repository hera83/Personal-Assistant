using api.Extensions;
using api.Infrastructure.AiAdapters;
using api.Managers.Settings.Dtos;
using api.Managers.Settings.Interfaces;
using api.Repositories.AiServerModels.Interfaces;
using api.Repositories.Avatars.Dtos;
using api.Repositories.Avatars.Interfaces;
using api.Repositories.ModelRoles.Interfaces;
using api.Repositories.UserSettings;
using api.Repositories.UserSettings.Dtos;
using api.Repositories.UserSettings.Interfaces;

namespace api.Managers.Settings;

public class SettingsManager(
    IUserSettingRepository userSettings,
    IAvatarRepository avatars,
    IModelRoleRepository modelRoles,
    IAiServerModelRepository aiServerModels) : ISettingsManager
{
    /// <summary>Det største billede, der tages imod.</summary>
    public const long MaxAvatarBytes = 2 * 1024 * 1024;

    public async Task<SettingsDto> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        // Stemmerne er dem, der er aktiveret på serveren til rollen Tale ud (step 12).
        var roles = await modelRoles.GetAllAsync(cancellationToken);
        var speechOut = roles.FirstOrDefault(x => x.Role == AiModelRoles.SpeechOut);
        var voices = speechOut is null
            ? []
            : (await aiServerModels.GetForServerAsync(speechOut.AiServerId, cancellationToken))
                .Where(x => x.Capabilities.Contains(AiModelCapabilities.Speech))
                .Select(x => x.Name)
                .Order(StringComparer.Ordinal)
                .ToList();
        return new SettingsDto
        {
            Settings = await userSettings.GetAsync(userId, cancellationToken),
            Avatar = await avatars.GetAsync(userId, cancellationToken),
            Voices = voices,
            DefaultVoice = speechOut?.ModelName,
            TranscriptionAvailable = roles.Any(x => x.Role == AiModelRoles.Transcription)
        };
    }

    public async Task<SettingsDto> SaveAsync(Guid userId, SaveUserSettingDto dto, CancellationToken cancellationToken = default)
    {
        var name = dto.AssistantName.Trim();
        var wakeWord = dto.WakeWord?.Trim();
        await userSettings.SaveAsync(userId, new SaveUserSettingDto
        {
            AssistantName = name,
            WakeWord = string.IsNullOrEmpty(wakeWord) || string.Equals(wakeWord, name, StringComparison.OrdinalIgnoreCase) ? null : wakeWord,
            Soul = dto.Soul.Replace("\r\n", "\n").Trim(),
            SaveConversationHistory = dto.SaveConversationHistory,
            LearningAndMemory = dto.LearningAndMemory,
            UseDocumentsInAnswers = dto.UseDocumentsInAnswers,
            Theme = dto.Theme,
            Voice = string.IsNullOrWhiteSpace(dto.Voice) ? null : dto.Voice.Trim(),
            SpeechRate = Math.Clamp(dto.SpeechRate, UserSettingDefaults.MinSpeechRate, UserSettingDefaults.MaxSpeechRate),
            RetranscribeMode = dto.RetranscribeMode,
            LiveSuggestionMinutes = UserSettingDefaults.LiveSuggestionChoices.Contains(dto.LiveSuggestionMinutes) ? dto.LiveSuggestionMinutes : UserSettingDefaults.LiveSuggestionMinutes
        }, cancellationToken);
        return await GetAsync(userId, cancellationToken);
    }

    public async Task<SetAvatarResultDto> SetAvatarAsync(Guid userId, UploadAvatarDto upload, CancellationToken cancellationToken = default)
    {
        if (upload.Length <= 0)
        {
            return new SetAvatarResultDto { Outcome = SetAvatarOutcome.Empty };
        }

        if (upload.Length > MaxAvatarBytes)
        {
            return new SetAvatarResultDto { Outcome = SetAvatarOutcome.TooLarge };
        }

        // Endelsen og indholdet skal begge være et tilladt billede og passe sammen.
        var extension = Path.GetExtension(upload.FileName).ToLowerInvariant();
        var contentType = ImageFileHelper.ContentTypeForExtension(extension);
        var header = new byte[ImageFileHelper.HeaderLength];
        var read = contentType is null || !upload.Content.CanSeek ? 0 : await upload.Content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        if (contentType is null || ImageFileHelper.DetectContentType(header.AsSpan(0, read)) != contentType)
        {
            return new SetAvatarResultDto { Outcome = SetAvatarOutcome.InvalidType };
        }

        upload.Content.Position = 0;
        var avatar = await avatars.SaveAsync(userId, new SaveAvatarDto
        {
            Content = upload.Content,
            OriginalFileName = upload.FileName,
            ContentType = contentType,
            Extension = extension
        }, cancellationToken);
        return new SetAvatarResultDto { Outcome = SetAvatarOutcome.Success, Avatar = avatar };
    }
}
