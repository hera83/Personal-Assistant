using api.Data.Models;
using api.Infrastructure.Connections;

namespace api.Managers.Mail.Dtos;

/// <summary>Postkassen fra formularen under Indstillinger → Postkasse, før den er tjekket.</summary>
public class MailboxSettingsDto
{
    public string Address { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public SecretChange PasswordChange { get; set; } = SecretChange.Keep;
    public string? NewPassword { get; set; }
    public string ImapHost { get; set; } = string.Empty;
    public int ImapPort { get; set; } = 993;
    public MailSecurity ImapSecurity { get; set; } = MailSecurity.SslOnConnect;
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 465;
    public MailSecurity SmtpSecurity { get; set; } = MailSecurity.SslOnConnect;
    public int TimeoutSeconds { get; set; } = 30;
    public int InitialSyncDays { get; set; } = 30;
    public Guid? OwnerUserId { get; set; }
    public bool IsSystemSender { get; set; }
    public bool IsActive { get; set; } = true;
    public List<string> Folders { get; set; } = [];
}
