namespace web.ViewModels.AiServers;

/// <summary>Serverens seneste status til et badge og en forklaring.</summary>
public class ServerStatusViewModel
{
    public string Label { get; set; } = string.Empty;

    /// <summary>CSS-klassen til badget, fx badge-success.</summary>
    public string BadgeClass { get; set; } = string.Empty;

    public string? Message { get; set; }
    public string? CheckedText { get; set; }
    public string? Version { get; set; }
}
