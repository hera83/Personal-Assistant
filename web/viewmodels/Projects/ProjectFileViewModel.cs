namespace web.ViewModels.Projects;

/// <summary>En fil i projektets mappe.</summary>
public class ProjectFileViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Ikonet i sprite'en, fx file-text.</summary>
    public string Icon { get; set; } = string.Empty;

    /// <summary>Fx "Markdown · 12,3 kB · 25. nov. 2026 10.15".</summary>
    public string MetaText { get; set; } = string.Empty;
}
