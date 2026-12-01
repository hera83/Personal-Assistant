namespace web.ViewModels.Memory;

public class MemoryItemViewModel
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public string CategoryLabel { get; set; } = string.Empty;

    /// <summary>Ikonet i sprite'en for kategorien.</summary>
    public string Icon { get; set; } = string.Empty;

    /// <summary>Senest rettet i lokal tid.</summary>
    public string UpdatedText { get; set; } = string.Empty;

    /// <summary>Fx "Tilføjet af dig" eller "Fra en samtale".</summary>
    public string SourceText { get; set; } = string.Empty;

    /// <summary>Samtalen, den kom fra, når den stadig findes.</summary>
    public Guid? SourceConversationId { get; set; }
}
