namespace web.Services.AssistantApi.Dtos.Conversations;

public class ConversationHitDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public DateTime LastMessageAt { get; set; }

    /// <summary>Uddraget omkring søgeordene, når de står i beskederne.</summary>
    public string? Excerpt { get; set; }
}
