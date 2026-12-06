namespace api.Dtos.Realtime;

/// <summary>
/// Samtalens projekt er skiftet under svaret, fx fordi assistenten knyttede samtalen til et projekt (protokol 9, step 67). Siden viser det nye projekt
/// øverst. projectId og projectName er null, når samtalen ikke længere hører til et projekt.
/// </summary>
public class ConversationProjectMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.ConversationProject;
    public Guid ConversationId { get; set; }

    /// <summary>Svaret, der skiftede projektet.</summary>
    public Guid? MessageId { get; set; }

    public Guid? ProjectId { get; set; }
    public string? ProjectName { get; set; }
}
