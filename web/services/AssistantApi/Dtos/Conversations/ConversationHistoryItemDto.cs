namespace web.Services.AssistantApi.Dtos.Conversations;

public class ConversationHistoryItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public DateTime LastMessageAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public int MessageCount { get; set; }

    /// <summary>Projektet, samtalen hører til (step 18), eller null.</summary>
    public Guid? ProjectId { get; set; }
}
