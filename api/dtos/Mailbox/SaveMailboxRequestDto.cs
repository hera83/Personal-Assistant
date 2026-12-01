using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Mailbox;

/// <summary>Postkassen fra Indstillinger → Postkasse. Resten tjekkes i managers/Mail/ (adresse, servere, mapper og adgangskode).</summary>
public class SaveMailboxRequestDto
{
    [Required(ErrorMessage = "Skriv postkassens mailadresse.")]
    [StringLength(254)]
    public string Address { get; set; } = string.Empty;

    [StringLength(200)]
    public string SenderName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv brugernavnet til postkassen.")]
    [StringLength(254)]
    public string UserName { get; set; } = string.Empty;

    /// <summary>Keep (behold), Replace (med NewPassword) eller Clear. Et tomt felt i formularen betyder behold (connections.md regel 3).</summary>
    [AllowedValues("Keep", "Replace", "Clear", ErrorMessage = "PasswordChange skal være Keep, Replace eller Clear.")]
    public string PasswordChange { get; set; } = "Keep";

    [StringLength(500)]
    public string? NewPassword { get; set; }

    [Required(ErrorMessage = "Skriv IMAP-serverens navn.")]
    [StringLength(253)]
    public string ImapHost { get; set; } = string.Empty;

    [Range(1, 65535, ErrorMessage = "Porten skal være mellem 1 og 65535.")]
    public int ImapPort { get; set; } = 993;

    [AllowedValues("SslOnConnect", "StartTls", ErrorMessage = "ImapSecurity skal være SslOnConnect eller StartTls.")]
    public string ImapSecurity { get; set; } = "SslOnConnect";

    [Required(ErrorMessage = "Skriv SMTP-serverens navn.")]
    [StringLength(253)]
    public string SmtpHost { get; set; } = string.Empty;

    [Range(1, 65535, ErrorMessage = "Porten skal være mellem 1 og 65535.")]
    public int SmtpPort { get; set; } = 465;

    [AllowedValues("SslOnConnect", "StartTls", ErrorMessage = "SmtpSecurity skal være SslOnConnect eller StartTls.")]
    public string SmtpSecurity { get; set; } = "SslOnConnect";

    [Range(5, 300, ErrorMessage = "Timeout skal være mellem 5 og 300 sekunder.")]
    public int TimeoutSeconds { get; set; } = 30;

    [Range(1, 365, ErrorMessage = "Antal dage skal være mellem 1 og 365.")]
    public int InitialSyncDays { get; set; } = 30;

    public Guid? OwnerUserId { get; set; }
    public bool IsSystemSender { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>Mapperne, der overvåges. Tom: INBOX.</summary>
    public List<string> Folders { get; set; } = [];
}
