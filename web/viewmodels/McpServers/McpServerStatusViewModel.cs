namespace web.ViewModels.McpServers;

/// <summary>Serverens status som mærke: Svarer, Fejl, Ikke tjekket eller Slået fra.</summary>
public class McpServerStatusViewModel
{
    public string Label { get; set; } = string.Empty;
    public string BadgeClass { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string? CheckedText { get; set; }
    public string? Version { get; set; }
}
