namespace api.Data.Models;

/// <summary>
/// Et projekt som arbejdsrum (step 18): navn, beskrivelse, status, tags og projektets mappe under Projekter i dokumenterne. Samtaler,
/// møder og opgaver kan høre til projektet. Bruger-ejet.
/// </summary>
public class Project : EntityBase
{
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ProjectStatus Status { get; set; } = ProjectStatus.Active;

    /// <summary>Tags i den rækkefølge, brugeren skrev dem (en JSON-kolonne).</summary>
    public List<string> Tags { get; set; } = [];

    /// <summary>Projektets mappe "Projekter/&lt;navn&gt;", eller null, når den er slettet.</summary>
    public Guid? FolderId { get; set; }

    public DocumentFolder? Folder { get; set; }
    public List<ProjectNote> Notes { get; set; } = [];
}
