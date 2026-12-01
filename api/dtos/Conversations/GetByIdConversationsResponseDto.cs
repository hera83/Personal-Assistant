namespace api.Dtos.Conversations;

public class GetByIdConversationsResponseDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastMessageAt { get; set; }
    public List<ConversationMessageItemDto> Messages { get; set; } = [];

    /// <summary>Projektet, samtalen hører til (step 18), eller null.</summary>
    public Guid? ProjectId { get; set; }
}
