using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Repositories.AiServerModels.Interfaces;
using api.Repositories.ModelRoles.Interfaces;
using api.Repositories.UserSettings;
using api.Repositories.UserSettings.Interfaces;

namespace api.Managers.Conversations;

/// <summary>
/// Den fælles hjælper, der finder serveren og stemmen til oplæsning: rollen Tale ud med brugerens egen stemme og hastighed. Bruges af
/// svarene (ConversationManager) og oplæsningen af dokumenter (ReadAloudManager, step 56), der kalder den med deres egne repositories,
/// fordi managers ikke kalder hinanden (managers.md regel 6).
/// </summary>
public static class SpeechTargets
{
    /// <summary>Serveren og stemmen til oplæsning. null, når rollen Tale ud ikke er sat, dens server er slået fra, eller den ikke kan tale.</summary>
    public static async Task<SpeechTarget?> ResolveAsync(Guid userId, IModelRoleRepository modelRoles, AiAdapterFactory adapters,
        IUserSettingRepository userSettings, IAiServerModelRepository aiServerModels, CancellationToken cancellationToken = default)
    {
        var selection = await modelRoles.GetSelectionAsync(AiModelRoles.SpeechOut, cancellationToken);
        if (selection is null || !selection.ServerIsActive)
        {
            return null;
        }

        var adapter = adapters.Get(selection.ServerType);
        if (!adapter.CapabilitiesFor(selection.ServerCapabilities).HasFlag(AiServerCapabilities.TextToSpeech))
        {
            return null;
        }

        // Brugerens egen stemme bruges, når den stadig er aktiveret på samme server. Ellers rollens.
        var settings = await userSettings.GetAsync(userId, cancellationToken);
        var voice = selection.ModelName;
        if (!string.IsNullOrWhiteSpace(settings.Voice) && settings.Voice != voice &&
            await aiServerModels.FindAsync(selection.AiServerId, settings.Voice, cancellationToken) is { } chosen &&
            chosen.Capabilities.Contains(AiModelCapabilities.Speech))
        {
            voice = chosen.Name;
        }

        return new SpeechTarget(adapter, new AiServerConnection(selection.BaseUrl, selection.ApiKey, selection.RequestTimeoutSeconds), voice,
            Math.Clamp(settings.SpeechRate, UserSettingDefaults.MinSpeechRate, UserSettingDefaults.MaxSpeechRate));
    }
}
