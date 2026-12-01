namespace web.ViewModels.Deliverables;

/// <summary>Siden Leverancer: alle brugerens projektplaner og POC-specifikationer, nyeste først.</summary>
public class IndexDeliverablesViewModel
{
    public List<DeliverableItemViewModel> Items { get; set; } = [];
    public bool Working { get; set; }
    public string? Message { get; set; }
    public string? Error { get; set; }
}
