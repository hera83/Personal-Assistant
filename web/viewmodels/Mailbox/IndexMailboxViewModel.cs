using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.Mailbox;

/// <summary>Fanen Indstillinger → Postkasse (step 20): assistentens postkasse, dens status og formularen.</summary>
public class IndexMailboxViewModel
{
    public bool HasMailbox { get; set; }

    [Required(ErrorMessage = "Skriv postkassens mailadresse.")]
    [EmailAddress(ErrorMessage = "Skriv en gyldig mailadresse.")]
    [StringLength(254, ErrorMessage = "Adressen må højst være {1} tegn.")]
    [Display(Name = "Adresse")]
    public string Address { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Afsendernavn (valgfrit)")]
    public string? SenderName { get; set; }

    [Required(ErrorMessage = "Skriv brugernavnet til postkassen.")]
    [StringLength(254, ErrorMessage = "Brugernavnet må højst være {1} tegn.")]
    [Display(Name = "Brugernavn")]
    public string UserName { get; set; } = string.Empty;

    public bool HasPassword { get; set; }

    [StringLength(500, ErrorMessage = "Adgangskoden må højst være {1} tegn.")]
    [DataType(DataType.Password)]
    [Display(Name = "Adgangskode")]
    public string? NewPassword { get; set; }

    /// <summary>Adgangskoden sendes aldrig tilbage til browseren og skal skrives igen, når formularen vises igen med en fejl.</summary>
    public bool PasswordMustBeRetyped { get; set; }

    [Required(ErrorMessage = "Skriv IMAP-serverens navn.")]
    [StringLength(253, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "IMAP-server")]
    public string ImapHost { get; set; } = string.Empty;

    [Range(1, 65535, ErrorMessage = "Porten skal være mellem {1} og {2}.")]
    [Display(Name = "IMAP-port")]
    public int ImapPort { get; set; } = 993;

    [Required]
    [Display(Name = "Sikkerhed (IMAP)")]
    public string ImapSecurity { get; set; } = "SslOnConnect";

    [Required(ErrorMessage = "Skriv SMTP-serverens navn.")]
    [StringLength(253, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "SMTP-server")]
    public string SmtpHost { get; set; } = string.Empty;

    [Range(1, 65535, ErrorMessage = "Porten skal være mellem {1} og {2}.")]
    [Display(Name = "SMTP-port")]
    public int SmtpPort { get; set; } = 465;

    [Required]
    [Display(Name = "Sikkerhed (SMTP)")]
    public string SmtpSecurity { get; set; } = "SslOnConnect";

    [StringLength(2000, ErrorMessage = "Mapperne må højst fylde {1} tegn.")]
    [Display(Name = "Mapper, der overvåges")]
    public string Folders { get; set; } = "INBOX";

    [Range(1, 365, ErrorMessage = "Antal dage skal være mellem {1} og {2}.")]
    [Display(Name = "Hent mails fra så mange dage tilbage første gang")]
    public int InitialSyncDays { get; set; } = 30;

    [Range(5, 300, ErrorMessage = "Timeout skal være mellem {1} og {2} sekunder.")]
    [Display(Name = "Timeout i sekunder")]
    public int TimeoutSeconds { get; set; } = 30;

    [Display(Name = "Ejer")]
    public Guid? OwnerUserId { get; set; }

    [Display(Name = "Systemets afsender")]
    public bool IsSystemSender { get; set; }

    [Display(Name = "Aktiv")]
    public bool IsActive { get; set; } = true;

    public MailboxStatusViewModel Imap { get; set; } = new();
    public MailboxStatusViewModel Smtp { get; set; } = new();
    public string? LastSyncedText { get; set; }

    /// <summary>Mapperne på serveren fra den seneste Test forbindelse.</summary>
    public List<string> ServerFolders { get; set; } = [];

    public List<SelectListItem> Owners { get; set; } = [];
    public List<SelectListItem> SecurityOptions { get; set; } = [];
    public string? Message { get; set; }
    public string? Error { get; set; }
}
