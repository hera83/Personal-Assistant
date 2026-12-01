namespace web.Services.AssistantApi.Dtos.Conversations;

/// <summary>Svaret fra Conversations/Search: samtalerne, der passer, bedste først.</summary>
public class ConversationSearchDto
{
    public List<ConversationHitDto> Hits { get; set; } = [];
}
