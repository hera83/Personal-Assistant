using api.Data.Models;

namespace api.Managers.Mail.Dtos;

/// <summary>
/// Postkassen set fra en bruger: om brugeren ejer den (og kan læse og sende med assistenten), om der kan sendes som Systemets afsender, og
/// for ejeren adressen, status og antal ulæste.
/// </summary>
public class MailStatusDto
{
    public bool HasMailbox { get; set; }
    public bool CanSend { get; set; }
    public bool SystemSenderAvailable { get; set; }
    public string? Address { get; set; }
    public ConnectionStatus? ImapStatus { get; set; }
    public string? ImapStatusMessage { get; set; }
    public DateTime? LastSyncedAt { get; set; }
    public int UnreadCount { get; set; }
}
