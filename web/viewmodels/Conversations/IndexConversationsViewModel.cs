namespace web.ViewModels.Conversations;

/// <summary>Siden Samtaler: historikken side for side eller resultaterne af en søgning.</summary>
public class IndexConversationsViewModel
{
    /// <summary>Søgningen, eller null, når siden viser historikken.</summary>
    public string? Query { get; set; }

    public bool IsSearch => Query is not null;

    /// <summary>Gem samtalehistorik er slået fra, så nye samtaler ikke kommer på listen.</summary>
    public bool HistoryOff { get; set; }

    public List<ConversationItemViewModel> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; } = 1;
    public int PageCount { get; set; } = 1;
    public string? Message { get; set; }
    public string? Error { get; set; }
}
