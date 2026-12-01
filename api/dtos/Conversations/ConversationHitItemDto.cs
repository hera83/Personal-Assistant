namespace api.Dtos.Conversations;

/// <summary>En samtale, der passer til søgningen, med det bedste uddrag fra beskederne (ellers null).</summary>
public class ConversationHitItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public DateTime LastMessageAt { get; set; }
    public string? Excerpt { get; set; }
}
