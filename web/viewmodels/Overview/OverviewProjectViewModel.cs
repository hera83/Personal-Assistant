namespace web.ViewModels.Overview;

/// <summary>Et aktivt projekt i Overblik.</summary>
public class OverviewProjectViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Fx "2 samtaler · 1 møde · 3 åbne opgaver".</summary>
    public string CountsText { get; set; } = string.Empty;
}
