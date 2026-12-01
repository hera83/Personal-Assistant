namespace api.Tools.ConversationSearching.Dtos;

/// <summary>Resultatet af Søg i tidligere samtaler til modellen.</summary>
public class ConversationSearchResultsDto
{
    public List<ConversationResultDto> Conversations { get; set; } = [];
    public string? Note { get; set; }
}
