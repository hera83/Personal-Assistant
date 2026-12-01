namespace web.Services.AssistantApi.Dtos.Mailbox;

/// <summary>Postkassen, som den gemmes i api. PasswordChange er Keep, Replace (med NewPassword) eller Clear.</summary>
public class SaveMailboxRequestDto
{
    public string Address { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string PasswordChange { get; set; } = "Keep";
    public string? NewPassword { get; set; }
    public string ImapHost { get; set; } = string.Empty;
    public int ImapPort { get; set; }
    public string ImapSecurity { get; set; } = "SslOnConnect";
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; }
    public string SmtpSecurity { get; set; } = "SslOnConnect";
    public int TimeoutSeconds { get; set; }
    public int InitialSyncDays { get; set; }
    public Guid? OwnerUserId { get; set; }
    public bool IsSystemSender { get; set; }
    public bool IsActive { get; set; }
    public List<string> Folders { get; set; } = [];
}
