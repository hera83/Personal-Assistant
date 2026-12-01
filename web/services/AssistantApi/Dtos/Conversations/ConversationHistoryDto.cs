namespace web.Services.AssistantApi.Dtos.Conversations;

/// <summary>En side af historikken fra Conversations/GetAll, nyeste først.</summary>
public class ConversationHistoryDto
{
    public List<ConversationHistoryItemDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Skip { get; set; }
    public int Take { get; set; }
}
