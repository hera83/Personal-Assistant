namespace web.ViewModels.Overview;

/// <summary>En af de nyeste samtaler i Overblik.</summary>
public class OverviewConversationViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;

    /// <summary>Fx "25. nov. 2026 10.15 · 12 beskeder · Kundeportal".</summary>
    public string MetaText { get; set; } = string.Empty;
}
