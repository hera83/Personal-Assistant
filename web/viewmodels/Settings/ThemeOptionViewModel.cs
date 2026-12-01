namespace web.ViewModels.Settings;

/// <summary>Et tema til radioknapperne: værdien i api, teksten og ikonet.</summary>
public class ThemeOptionViewModel
{
    public string Value { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Hint { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
}
