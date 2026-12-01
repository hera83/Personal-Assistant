namespace web.ViewModels.Projects;

/// <summary>En fane på projektsiden.</summary>
public class ProjectTabViewModel
{
    /// <summary>Værdien i adressen (?fane=).</summary>
    public string Key { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;

    /// <summary>Antallet efter navnet, eller null.</summary>
    public int? Count { get; set; }

    public bool Active { get; set; }
}
