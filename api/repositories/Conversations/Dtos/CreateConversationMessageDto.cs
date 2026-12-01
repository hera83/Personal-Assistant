using api.Data.Models;

namespace api.Repositories.Conversations.Dtos;

public class CreateConversationMessageDto
{
    public Guid ConversationId { get; set; }
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public ConversationMessageStatus Status { get; set; } = ConversationMessageStatus.Complete;
    public string? ModelName { get; set; }

    /// <summary>Assistentens svar: afsnittene fra dokumenterne som JSON.</summary>
    public string? SourcesJson { get; set; }

    /// <summary>Brugerens besked: de vedhæftede filer som JSON.</summary>
    public string? AttachmentsJson { get; set; }

    /// <summary>Brugerens besked: "voice", når den er sagt (ConversationMessageSources), ellers null.</summary>
    public string? Source { get; set; }
}
