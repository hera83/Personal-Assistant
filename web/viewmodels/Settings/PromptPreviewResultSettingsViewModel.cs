namespace web.ViewModels.Settings;

/// <summary>Svaret til js/settings.js: systembeskeden eller en fejl.</summary>
public class PromptPreviewResultSettingsViewModel
{
    public string? Prompt { get; set; }
    public string? Error { get; set; }
}
