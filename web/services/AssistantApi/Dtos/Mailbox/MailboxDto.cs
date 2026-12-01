namespace web.Services.AssistantApi.Dtos.Mailbox;

/// <summary>Assistentens postkasse fra api (step 20). Aldrig adgangskoden, kun om der er en.</summary>
public class MailboxDto
{
    public Guid Id { get; set; }
    public string Address { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public bool HasPassword { get; set; }
    public string ImapHost { get; set; } = string.Empty;
    public int ImapPort { get; set; }
    public string ImapSecurity { get; set; } = string.Empty;
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; }
    public string SmtpSecurity { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; }
    public int InitialSyncDays { get; set; }
    public Guid? OwnerUserId { get; set; }
    public bool IsSystemSender { get; set; }
    public bool IsActive { get; set; }
    public string ImapStatus { get; set; } = string.Empty;
    public string? ImapStatusMessage { get; set; }
    public DateTime? ImapCheckedAt { get; set; }
    public string SmtpStatus { get; set; } = string.Empty;
    public string? SmtpStatusMessage { get; set; }
    public DateTime? SmtpCheckedAt { get; set; }
    public DateTime? LastSyncedAt { get; set; }
    public List<string> Folders { get; set; } = [];
    public DateTime UpdatedAt { get; set; }
}
