namespace web.ViewModels.Projects;

/// <summary>En samtale i projektet.</summary>
public class ProjectConversationViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }

    /// <summary>Fx "25. nov. 2026 10.15 · 12 beskeder".</summary>
    public string MetaText { get; set; } = string.Empty;
}
