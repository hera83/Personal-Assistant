namespace api.Dtos.Conversations;

/// <summary>En samtale, der passer til søgningen, med det bedste uddrag fra beskederne (ellers null).</summary>
public class ConversationHitItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public DateTime LastMessageAt { get; set; }
    public string? Excerpt { get; set; }

    /// <summary>Projektet, samtalen hører til (step 67), eller null. Samtaler i projekter står ikke i GetAll, men findes af søgningen.</summary>
    public Guid? ProjectId { get; set; }

    public string? ProjectName { get; set; }
}
