namespace web.ViewModels.People;

/// <summary>Personregistret: brugeren selv øverst og så de andre efter navn.</summary>
public class IndexPeopleViewModel
{
    public bool LearningAndMemory { get; set; }

    /// <summary>Er en person markeret med Det er mig? Ellers står boksen Opret dig selv øverst.</summary>
    public bool HasSelf { get; set; }

    public List<PersonListItemViewModel> People { get; set; } = [];
    public string? Message { get; set; }
    public string? Error { get; set; }
}
