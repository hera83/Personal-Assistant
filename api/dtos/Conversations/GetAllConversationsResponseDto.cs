namespace api.Dtos.Conversations;

/// <summary>En side af historikken, nyeste først. Midlertidige samtaler er ikke med.</summary>
public class GetAllConversationsResponseDto
{
    public List<ConversationHistoryItemDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Skip { get; set; }
    public int Take { get; set; }
}
