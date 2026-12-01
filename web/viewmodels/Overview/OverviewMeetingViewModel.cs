namespace web.ViewModels.Overview;

/// <summary>Et af de nyeste møder i Overblik.</summary>
public class OverviewMeetingViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;

    /// <summary>ready, recording, paused eller stopped (data-status på mærket).</summary>
    public string StatusKind { get; set; } = string.Empty;

    public string StatusLabel { get; set; } = string.Empty;

    /// <summary>Optagelsen er færdig, så linket går til mødet og ikke til optagelsen.</summary>
    public bool IsStopped { get; set; }

    /// <summary>Fx "25. nov. 2026 10.15 · Kundeportal".</summary>
    public string MetaText { get; set; } = string.Empty;
}
