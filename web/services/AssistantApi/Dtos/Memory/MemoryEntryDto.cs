namespace web.Services.AssistantApi.Dtos.Memory;

public class MemoryEntryDto
{
    public Guid Id { get; set; }

    /// <summary>People, Projects, Preferences eller Other (MemoryCategories).</summary>
    public string Category { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    /// <summary>Approved eller Suggested.</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>User, Conversation eller Meeting.</summary>
    public string Source { get; set; } = string.Empty;

    public Guid? SourceConversationId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
