using api.Data.Models;
using api.Infrastructure.Connections;

namespace api.Repositories.Mailboxes.Dtos;

/// <summary>Postkassen, som den gemmes. Felterne er allerede tjekket af manageren.</summary>
public class SaveMailboxDto
{
    public string Address { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public SecretChange PasswordChange { get; set; } = SecretChange.Keep;

    /// <summary>Den nye adgangskode i klartekst, når PasswordChange er Replace.</summary>
    public string? NewPassword { get; set; }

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

    /// <summary>De mapper, der overvåges, i rækkefølge og uden dubletter.</summary>
    public List<string> Folders { get; set; } = [];
}
