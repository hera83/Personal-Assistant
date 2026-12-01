namespace web.ViewModels.Projects;

/// <summary>Et projekt på siden Projekter.</summary>
public class ProjectCardViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>active, onhold eller completed (data-status på mærket).</summary>
    public string StatusKind { get; set; } = string.Empty;

    public string StatusLabel { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];

    /// <summary>Fx "2 samtaler · 1 møde · 3 åbne opgaver".</summary>
    public string CountsText { get; set; } = string.Empty;

    public string UpdatedText { get; set; } = string.Empty;
}
