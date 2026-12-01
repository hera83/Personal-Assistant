using api.Data.Models;

namespace api.Repositories.Mailboxes.Dtos;

/// <summary>
/// Forbindelsen til postkassen med den dekrypterede adgangskode (connections.md regel 4). Gives kun videre til mail-servicen ved hvert kald
/// og må aldrig logges eller sendes ud af appen.
/// </summary>
public class MailboxConnectionDto
{
    public Guid Id { get; set; }
    public string Address { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string? Password { get; set; }
    public string ImapHost { get; set; } = string.Empty;
    public int ImapPort { get; set; }
    public MailSecurity ImapSecurity { get; set; }
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; }
    public MailSecurity SmtpSecurity { get; set; }
    public int TimeoutSeconds { get; set; }
    public int InitialSyncDays { get; set; }
    public Guid? OwnerUserId { get; set; }
    public bool IsSystemSender { get; set; }
    public bool IsActive { get; set; }
    public ConnectionStatus ImapStatus { get; set; }
    public ConnectionStatus SmtpStatus { get; set; }
    public List<MailboxFolderDto> Folders { get; set; } = [];
}
