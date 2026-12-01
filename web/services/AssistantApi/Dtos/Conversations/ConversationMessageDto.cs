namespace web.Services.AssistantApi.Dtos.Conversations;

public class ConversationMessageDto
{
    public Guid Id { get; set; }

    /// <summary>user eller assistant.</summary>
    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    /// <summary>Complete, Streaming, Cancelled eller Failed.</summary>
    public string Status { get; set; } = string.Empty;

    public string? Model { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Værktøjskaldene i svaret (kun assistentens beskeder).</summary>
    public List<ConversationToolCallDto> ToolCalls { get; set; } = [];

    /// <summary>Afsnittene fra dokumenterne, svaret fik med (kun assistentens beskeder).</summary>
    public List<ConversationSourceDto> Sources { get; set; } = [];

    /// <summary>De vedhæftede filer (kun brugerens beskeder).</summary>
    public List<ConversationAttachmentDto> Attachments { get; set; } = [];

    /// <summary>"voice", når brugerens besked er sagt (tale ind), ellers null.</summary>
    public string? Source { get; set; }
}
