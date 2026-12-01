using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Assistant;
using web.Services.AssistantApi.Dtos.Settings;

namespace web.ViewModels.Settings;

public static class SettingsViewModelMapper
{
    /// <summary>Det største billede, api tager imod (SettingsManager.MaxAvatarBytes).</summary>
    public const long MaxAvatarBytes = 2 * 1024 * 1024;

    /// <summary>Endelserne, api tager imod. Indholdet tjekkes i api.</summary>
    public static readonly string[] AvatarExtensions = [".png", ".jpg", ".jpeg", ".webp"];

    /// <summary>Grænserne for talehastigheden i procent (som UserSettingDefaults i api: 0,7-1,5).</summary>
    public const int MinSpeechRatePercent = 70;
    public const int MaxSpeechRatePercent = 150;

    /// <summary>Forslag under møder: standarden og valgene i minutter (som UserSettingDefaults i api, step 17).</summary>
    public const int DefaultLiveSuggestionMinutes = 2;

    private static readonly (int Minutes, string Label)[] LiveSuggestionChoices =
    [
        (0, "Slået fra"),
        (1, "Hvert minut"),
        (2, "Hvert andet minut"),
        (5, "Hvert femte minut"),
        (10, "Hvert tiende minut")
    ];

    private static readonly (int Percent, string Label)[] SpeechRates =
    [
        (80, "Langsom"),
        (90, "Lidt langsom"),
        (100, "Normal"),
        (115, "Lidt hurtig"),
        (130, "Hurtig")
    ];

    private static readonly List<ThemeOptionViewModel> Themes =
    [
        new() { Value = SettingsThemes.System, Label = "Som enheden", Hint = "Lyst eller mørkt efter enhedens indstilling.", Icon = "monitor" },
        new() { Value = SettingsThemes.Light, Label = "Lyst", Hint = "Altid lyst.", Icon = "sun" },
        new() { Value = SettingsThemes.Dark, Label = "Mørkt", Hint = "Altid mørkt.", Icon = "moon" }
    ];

    public static IndexSettingsViewModel ToIndexSettingsViewModel(this SettingsDto settings, string? message, string? error) => new()
    {
        AssistantName = settings.AssistantName,
        WakeWord = settings.WakeWord,
        Voice = settings.Voice,
        SpeechRatePercent = ToPercent(settings.SpeechRate),
        VoiceOptions = VoiceOptions(settings, settings.Voice),
        SpeechRateOptions = SpeechRateOptions(ToPercent(settings.SpeechRate)),
        RetranscribeMode = RetranscribeModeOf(settings.RetranscribeMode),
        RetranscribeOptions = RetranscribeOptions(RetranscribeModeOf(settings.RetranscribeMode)),
        TranscriptionAvailable = settings.TranscriptionAvailable,
        LiveSuggestionMinutes = LiveSuggestionMinutesOf(settings.LiveSuggestionMinutes),
        LiveSuggestionOptions = LiveSuggestionOptions(LiveSuggestionMinutesOf(settings.LiveSuggestionMinutes)),
        Theme = settings.Theme,
        SavedTheme = settings.Theme,
        AvatarUrl = AvatarUrl(settings.Avatar?.Version),
        AvatarText = settings.Avatar is null ? null : $"{settings.Avatar.OriginalFileName} · {settings.Avatar.SizeBytes.ToByteSizeDisplay()}",
        SavedText = SavedText(settings.UpdatedAt),
        Message = message,
        Error = error,
        ThemeOptions = Themes
    };

    /// <summary>Felterne, som kun vises, fyldes igen, når formularen vises med fejl (controllers.md regel 33).</summary>
    public static void Refill(this IndexSettingsViewModel model, SettingsDto settings)
    {
        model.SavedTheme = settings.Theme;
        model.AvatarUrl = AvatarUrl(settings.Avatar?.Version);
        model.AvatarText = settings.Avatar is null ? null : $"{settings.Avatar.OriginalFileName} · {settings.Avatar.SizeBytes.ToByteSizeDisplay()}";
        model.SavedText = SavedText(settings.UpdatedAt);
        model.ThemeOptions = Themes;
        model.VoiceOptions = VoiceOptions(settings, model.Voice);
        model.SpeechRateOptions = SpeechRateOptions(model.SpeechRatePercent);
        model.RetranscribeOptions = RetranscribeOptions(model.RetranscribeMode);
        model.TranscriptionAvailable = settings.TranscriptionAvailable;
        model.LiveSuggestionOptions = LiveSuggestionOptions(model.LiveSuggestionMinutes);
    }

    public static SoulSettingsViewModel ToSoulSettingsViewModel(this SettingsDto settings, string? message) => new()
    {
        Soul = settings.Soul,
        AssistantName = settings.AssistantName,
        DefaultSoul = settings.DefaultSoul,
        SavedText = SavedText(settings.UpdatedAt),
        Message = message
    };

    public static void Refill(this SoulSettingsViewModel model, SettingsDto settings)
    {
        model.AssistantName = settings.AssistantName;
        model.DefaultSoul = settings.DefaultSoul;
        model.SavedText = SavedText(settings.UpdatedAt);
    }

    public static PrivacySettingsViewModel ToPrivacySettingsViewModel(this SettingsDto settings, string? message) => new()
    {
        SaveConversationHistory = settings.SaveConversationHistory,
        LearningAndMemory = settings.LearningAndMemory,
        UseDocumentsInAnswers = settings.UseDocumentsInAnswers,
        SavedText = SavedText(settings.UpdatedAt),
        Message = message
    };

    public static void Refill(this PrivacySettingsViewModel model, SettingsDto settings) => model.SavedText = SavedText(settings.UpdatedAt);

    // Hver fane gemmer kun sine egne felter. Resten sendes uændret, fordi api altid gemmer hele sættet.
    public static UpdateSettingsRequestDto ToUpdateSettingsRequestDto(this IndexSettingsViewModel model, SettingsDto current) =>
        current.ToUpdateSettingsRequestDto(x =>
        {
            x.AssistantName = model.AssistantName;
            x.WakeWord = model.WakeWord;
            x.Voice = string.IsNullOrWhiteSpace(model.Voice) ? null : model.Voice.Trim();
            x.SpeechRate = model.SpeechRatePercent / 100.0;
            x.RetranscribeMode = RetranscribeModeOf(model.RetranscribeMode);
            x.LiveSuggestionMinutes = LiveSuggestionMinutesOf(model.LiveSuggestionMinutes);
            x.Theme = model.Theme;
        });

    public static UpdateSettingsRequestDto ToUpdateSettingsRequestDto(this SoulSettingsViewModel model, SettingsDto current) =>
        current.ToUpdateSettingsRequestDto(x => x.Soul = model.Soul ?? string.Empty);

    public static UpdateSettingsRequestDto ToUpdateSettingsRequestDto(this PrivacySettingsViewModel model, SettingsDto current) =>
        current.ToUpdateSettingsRequestDto(x =>
        {
            x.SaveConversationHistory = model.SaveConversationHistory;
            x.LearningAndMemory = model.LearningAndMemory;
            x.UseDocumentsInAnswers = model.UseDocumentsInAnswers;
        });

    public static PreviewPromptRequestDto ToPreviewPromptRequestDto(string assistantName, string? soul) => new()
    {
        AssistantName = assistantName,
        Soul = soul ?? string.Empty
    };

    public static PromptPreviewResultSettingsViewModel ToPromptPreviewResultSettingsViewModel(string? prompt, string? error) => new()
    {
        Prompt = prompt,
        Error = error
    };

    /// <summary>Adressen til billedet i web med versionen, så browseren kan gemme det, til der kommer et nyt.</summary>
    public static string? AvatarUrl(string? version) => string.IsNullOrEmpty(version) ? null : $"/Settings/Avatar?v={Uri.EscapeDataString(version)}";

    /// <summary>"Senest gemt 25. nov. 2026 17.28", eller null, når standardindstillingerne bruges.</summary>
    public static string? SavedText(DateTime? updatedAt) => updatedAt is { } saved ? $"Senest gemt {saved.ToLocalDisplay()}" : null;

    private static UpdateSettingsRequestDto ToUpdateSettingsRequestDto(this SettingsDto current, Action<UpdateSettingsRequestDto> change)
    {
        var request = new UpdateSettingsRequestDto
        {
            AssistantName = current.AssistantName,
            WakeWord = current.WakeWord,
            Soul = current.Soul,
            SaveConversationHistory = current.SaveConversationHistory,
            LearningAndMemory = current.LearningAndMemory,
            UseDocumentsInAnswers = current.UseDocumentsInAnswers,
            Theme = string.IsNullOrEmpty(current.Theme) ? SettingsThemes.System : current.Theme,
            Voice = current.Voice,
            SpeechRate = ToPercent(current.SpeechRate) / 100.0,
            RetranscribeMode = RetranscribeModeOf(current.RetranscribeMode),
            LiveSuggestionMinutes = LiveSuggestionMinutesOf(current.LiveSuggestionMinutes)
        };
        change(request);
        return request;
    }

    /// <summary>Talehastigheden i procent. 0 (et svar uden feltet) er normal hastighed.</summary>
    private static int ToPercent(double speechRate) =>
        speechRate <= 0 ? 100 : Math.Clamp((int)Math.Round(speechRate * 100), MinSpeechRatePercent, MaxSpeechRatePercent);

    // Standarden (rollen Tale ud's stemme) og de aktiverede stemmer. En valgt stemme, der ikke længere kan bruges, står med en forklaring.
    private static List<SelectListItem> VoiceOptions(SettingsDto settings, string? selected)
    {
        if (settings.Voices.Count == 0 && settings.DefaultVoice is null && string.IsNullOrEmpty(selected))
        {
            return [];
        }

        List<SelectListItem> options =
        [
            new(settings.DefaultVoice is null ? "Standard" : $"Standard ({settings.DefaultVoice})", string.Empty)
        ];
        options.AddRange(settings.Voices.Select(x => new SelectListItem(x, x)));
        if (!string.IsNullOrEmpty(selected) && !settings.Voices.Contains(selected))
        {
            options.Add(new SelectListItem($"{selected} (kan ikke bruges, standarden bruges)", selected));
        }

        return options;
    }

    /// <summary>En kendt værdi for Transskribér igen. Alt andet (fx en tom værdi fra et ældre api) er standarden Altid.</summary>
    public static string RetranscribeModeOf(string? mode) =>
        SettingsRetranscribeModes.All.FirstOrDefault(x => string.Equals(x, mode, StringComparison.OrdinalIgnoreCase)) ?? SettingsRetranscribeModes.Always;

    private static List<SelectListItem> RetranscribeOptions(string selected) =>
    [
        new("Altid", SettingsRetranscribeModes.Always, selected == SettingsRetranscribeModes.Always),
        new("Spørg efter mødet", SettingsRetranscribeModes.Ask, selected == SettingsRetranscribeModes.Ask),
        new("Aldrig", SettingsRetranscribeModes.Never, selected == SettingsRetranscribeModes.Never)
    ];

    /// <summary>Et kendt valg for Forslag under møder. Et api uden feltet (null) og ukendte værdier giver standarden.</summary>
    public static int LiveSuggestionMinutesOf(int? minutes) =>
        minutes is { } value && LiveSuggestionChoices.Any(x => x.Minutes == value) ? value : DefaultLiveSuggestionMinutes;

    private static List<SelectListItem> LiveSuggestionOptions(int selected) =>
        LiveSuggestionChoices
            .Select(x => new SelectListItem(x.Label, x.Minutes.ToString(CultureInfo.InvariantCulture), x.Minutes == selected))
            .ToList();

    private static List<SelectListItem> SpeechRateOptions(int selected)
    {
        var options = SpeechRates.Select(x => new SelectListItem(x.Label, x.Percent.ToString(CultureInfo.InvariantCulture))).ToList();
        if (SpeechRates.All(x => x.Percent != selected))
        {
            options.Add(new SelectListItem($"{selected} %", selected.ToString(CultureInfo.InvariantCulture)));
        }

        return options;
    }
}
