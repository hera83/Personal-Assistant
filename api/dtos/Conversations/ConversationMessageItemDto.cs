namespace api.Dtos.Conversations;

public class ConversationMessageItemDto
{
    public Guid Id { get; set; }

    /// <summary>user eller assistant.</summary>
    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    /// <summary>Complete, Streaming, Cancelled (stoppet af brugeren) eller Failed.</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Modellen, der skrev svaret (kun assistentens beskeder).</summary>
    public string? Model { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>Værktøjskaldene i svaret (kun assistentens beskeder).</summary>
    public List<ConversationToolCallItemDto> ToolCalls { get; set; } = [];

    /// <summary>Afsnittene fra dokumenterne, svaret fik med (kun assistentens beskeder).</summary>
    public List<ConversationSourceItemDto> Sources { get; set; } = [];

    /// <summary>De vedhæftede filer (kun brugerens beskeder).</summary>
    public List<ConversationAttachmentItemDto> Attachments { get; set; } = [];

    /// <summary>"voice", når brugerens besked er sagt (tale ind), ellers null.</summary>
    public string? Source { get; set; }
}
