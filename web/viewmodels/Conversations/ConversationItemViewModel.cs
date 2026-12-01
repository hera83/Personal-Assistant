namespace web.ViewModels.Conversations;

public class ConversationItemViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;

    /// <summary>Resuméet, eller uddraget fra en søgning, eller null.</summary>
    public string? Text { get; set; }

    /// <summary>Seneste besked i lokal tid, fx "25. nov. 2026 10.15".</summary>
    public string LastMessageText { get; set; } = string.Empty;

    /// <summary>Fx "12 beskeder", eller null i søgeresultater.</summary>
    public string? MessageCountText { get; set; }

    /// <summary>Projektet, samtalen hører til (step 18), eller null.</summary>
    public string? ProjectName { get; set; }
}
