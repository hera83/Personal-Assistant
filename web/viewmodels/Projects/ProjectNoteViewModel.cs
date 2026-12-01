namespace web.ViewModels.Projects;

/// <summary>En note i projektet.</summary>
public class ProjectNoteViewModel
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>Fx "25. nov. 2026 10.15" eller "Rettet 26. nov. 2026 09.00".</summary>
    public string WhenText { get; set; } = string.Empty;
}
