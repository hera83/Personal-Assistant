using api.Repositories.Conversations.Dtos;

namespace api.Managers.Memories.Dtos;

/// <summary>Søg i tidligere samtaler: de samtaler, der passer, bedste først.</summary>
public class ConversationSearchResultDto
{
    /// <summary>Gem samtalehistorik eller Læring og hukommelse er slået fra.</summary>
    public bool Disabled { get; set; }

    public List<ConversationHitDto> Hits { get; set; } = [];
}
