namespace web.Services.AssistantApi.Dtos.Mail;

/// <summary>Postkassen set fra brugeren: ejer (HasMailbox), kan sende (også fra Systemets afsender), adresse og status.</summary>
public class MailStatusDto
{
    public bool HasMailbox { get; set; }
    public bool CanSend { get; set; }
    public bool SystemSenderAvailable { get; set; }
    public string? Address { get; set; }
    public string? ImapStatus { get; set; }
    public string? ImapStatusMessage { get; set; }
    public DateTime? LastSyncedAt { get; set; }
    public int UnreadCount { get; set; }
}
