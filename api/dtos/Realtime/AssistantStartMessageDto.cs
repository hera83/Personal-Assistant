namespace api.Dtos.Realtime;

/// <summary>Brugerens besked er gemt, og assistentens svar begynder.</summary>
public class AssistantStartMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.AssistantStart;
    public Guid ConversationId { get; set; }
    public bool NewConversation { get; set; }
    public Guid UserMessageId { get; set; }
    public DateTime UserCreatedAt { get; set; }

    /// <summary>Assistentens svar. Alle assistant_delta og assistant_done har samme id.</summary>
    public Guid MessageId { get; set; }

    public DateTime CreatedAt { get; set; }
    public string Model { get; set; } = string.Empty;

    /// <summary>Antal ældre beskeder, der ikke er med i svaret, fordi samtalen er længere end kontekstvinduet.</summary>
    public int DroppedMessages { get; set; }

    /// <summary>Samtalens projekt (protokol 9, step 67), null uden projekt.</summary>
    public Guid? ProjectId { get; set; }

    public string? ProjectName { get; set; }
}
