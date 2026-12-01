namespace api.Repositories.Conversations.Dtos;

/// <summary>En side af historikken, nyeste først, og hvor mange samtaler der er i alt.</summary>
public class ConversationHistoryDto
{
    public List<ConversationListItemDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
}
