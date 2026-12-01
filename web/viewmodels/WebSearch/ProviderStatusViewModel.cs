namespace web.ViewModels.WebSearch;

/// <summary>Søgetjenestens seneste status på dansk med mærkets farve.</summary>
public class ProviderStatusViewModel
{
    public string Label { get; set; } = string.Empty;
    public string BadgeClass { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string? CheckedText { get; set; }
    public string? Version { get; set; }
}
