namespace api.Managers.WebSearch.Dtos;

public enum WebSearchOutcome
{
    Success,

    /// <summary>Der er ingen søgetjeneste under Indstillinger → Websøgning.</summary>
    NotConfigured,

    /// <summary>Søgetjenesten er slået fra.</summary>
    Inactive
}
