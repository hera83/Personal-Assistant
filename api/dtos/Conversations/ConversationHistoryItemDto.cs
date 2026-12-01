namespace api.Dtos.Conversations;

/// <summary>En samtale i historikken. Hedder ikke ConversationListItemDto, så den ikke kolliderer med repositoriets.</summary>
public class ConversationHistoryItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;

    /// <summary>Resuméet fra baggrundsjobbet, eller null, indtil samtalen har stået stille i Memory:IdleMinutes.</summary>
    public string? Summary { get; set; }

    public DateTime LastMessageAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public int MessageCount { get; set; }

    /// <summary>Projektet, samtalen hører til (step 18), eller null.</summary>
    public Guid? ProjectId { get; set; }
}
