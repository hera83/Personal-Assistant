namespace api.Dtos.Realtime;

/// <summary>
/// Sprogmodellens server fejlede, før noget af svaret var vist, og assistenten prøver igen (protokol 10, step 87). Svaret fortsætter med samme
/// messageId. Lykkes ingen af forsøgene, kommer error og assistant_done som før.
/// </summary>
public class AssistantRetryMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.AssistantRetry;
    public Guid MessageId { get; set; }

    /// <summary>Hvilket nyt forsøg det er (1, 2 …).</summary>
    public int Attempt { get; set; }

    /// <summary>Hvor mange nye forsøg der højst laves i svaret (Conversations:ServerRetries).</summary>
    public int MaxAttempts { get; set; }
}
