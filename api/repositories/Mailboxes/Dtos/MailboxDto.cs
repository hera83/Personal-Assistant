using api.Data.Models;

namespace api.Repositories.Mailboxes.Dtos;

/// <summary>Postkassen til visning. Aldrig adgangskoden, kun om der er en (connections.md regel 3).</summary>
public class MailboxDto
{
    public Guid Id { get; set; }
    public string Address { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public bool HasPassword { get; set; }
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
    public string? ImapStatusMessage { get; set; }
    public DateTime? ImapCheckedAt { get; set; }
    public ConnectionStatus SmtpStatus { get; set; }
    public string? SmtpStatusMessage { get; set; }
    public DateTime? SmtpCheckedAt { get; set; }
    public DateTime? LastSyncedAt { get; set; }
    public List<MailboxFolderDto> Folders { get; set; } = [];
    public DateTime UpdatedAt { get; set; }
}
