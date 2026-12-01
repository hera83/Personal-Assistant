using api.Infrastructure.AiAdapters.Dtos;

namespace api.Managers.Conversations.Dtos;

/// <summary>Prompten til sprogmodellen: systembeskeden og så mange af samtalens beskeder, som kontekstvinduet giver plads til.</summary>
public class PromptDto
{
    public List<AiChatMessageDto> Messages { get; set; } = [];

    /// <summary>Det anslåede antal tokens i prompten.</summary>
    public int EstimatedTokens { get; set; }

    /// <summary>Antal ældre beskeder, der ikke kom med.</summary>
    public int DroppedMessages { get; set; }
}
