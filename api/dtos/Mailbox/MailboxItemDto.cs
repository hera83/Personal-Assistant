namespace api.Dtos.Mailbox;

/// <summary>Postkassen til visning. Aldrig adgangskoden, kun om der er en (connections.md regel 3). De andre svar-DTO'er arver den.</summary>
public class MailboxItemDto
{
    public Guid Id { get; set; }
    public string Address { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public bool HasPassword { get; set; }
    public string ImapHost { get; set; } = string.Empty;
    public int ImapPort { get; set; }

    /// <summary>SslOnConnect (SSL/TLS) eller StartTls.</summary>
    public string ImapSecurity { get; set; } = string.Empty;

    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; }
    public string SmtpSecurity { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; }
    public int InitialSyncDays { get; set; }

    /// <summary>Brugeren, hvis assistent bruger postkassen, eller null.</summary>
    public Guid? OwnerUserId { get; set; }

    public bool IsSystemSender { get; set; }
    public bool IsActive { get; set; }

    /// <summary>Unknown, Ok eller Error.</summary>
    public string ImapStatus { get; set; } = string.Empty;

    public string? ImapStatusMessage { get; set; }
    public DateTime? ImapCheckedAt { get; set; }
    public string SmtpStatus { get; set; } = string.Empty;
    public string? SmtpStatusMessage { get; set; }
    public DateTime? SmtpCheckedAt { get; set; }

    /// <summary>Hvornår overvågningen sidst hentede mails uden fejl.</summary>
    public DateTime? LastSyncedAt { get; set; }

    /// <summary>Mapperne, der overvåges, fx INBOX.</summary>
    public List<string> Folders { get; set; } = [];

    public DateTime UpdatedAt { get; set; }
}
