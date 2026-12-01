namespace api.Dtos.Realtime;

/// <summary>Nye forslag til beslutninger og opgaver under mødet (step 17), sendt af baggrundsjobbet til brugerens åbne forbindelser.</summary>
public class MeetingSuggestionsMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.MeetingSuggestions;
    public Guid MeetingId { get; set; }
    public List<MeetingSuggestionItemDto> Suggestions { get; set; } = [];
}
