namespace web.ViewModels.ModelRoles;

/// <summary>
/// Et felt i VRAM-bjælken (SVG med viewBox 0-1000, så der ikke skal bruges style-attributter, som CSP forbyder).
/// X og Width er tekst med punktum som decimaltegn, så SVG kan læse dem uanset sprog.
/// </summary>
public class BarSegmentViewModel
{
    public string X { get; set; } = "0";
    public string Width { get; set; } = "0";

    /// <summary>bar-base, bar-kv, bar-free, bar-margin, bar-reserved eller bar-over.</summary>
    public string CssClass { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
}
