namespace api.Data.Models;

/// <summary>
/// Assistentens postkasse (step 20), som en administrator sætter op under Indstillinger → Postkasse (connections.md). Der er højst én.
/// IMAP til indgående og SMTP til udgående post med samme brugernavn og adgangskode. Postkassen har en ejer: kun ejerens assistent kan læse og
/// sende via værktøjerne, og de hentede mails tilhører ejeren. Den kan være Systemets afsender (Glemt adgangskode? og deling).
/// </summary>
public class Mailbox : EntityBase
{
    /// <summary>Postkassens mailadresse, som mails sendes fra.</summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>Navnet, modtagerne ser som afsender, fx assistentens navn. Tomt: kun adressen.</summary>
    public string SenderName { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    /// <summary>Adgangskoden krypteret med Connections:EncryptionKey (connections.md regel 2). Null uden adgangskode.</summary>
    public string? EncryptedPassword { get; set; }

    public string ImapHost { get; set; } = string.Empty;
    public int ImapPort { get; set; } = 993;
    public MailSecurity ImapSecurity { get; set; } = MailSecurity.SslOnConnect;

    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 465;
    public MailSecurity SmtpSecurity { get; set; } = MailSecurity.SslOnConnect;

    /// <summary>Timeout pr. kald til serveren i sekunder.</summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>Første gang hentes kun mails fra så mange dage tilbage.</summary>
    public int InitialSyncDays { get; set; } = 30;

    /// <summary>Brugeren, hvis assistent bruger postkassen. Null: ingen ejer, så der hentes ingen mails.</summary>
    public Guid? OwnerUserId { get; set; }

    /// <summary>Sendes systemets mails (Glemt adgangskode? og deling for brugere uden egen postkasse) fra postkassen?</summary>
    public bool IsSystemSender { get; set; }

    public bool IsActive { get; set; } = true;

    public ConnectionStatus ImapStatus { get; set; } = ConnectionStatus.Unknown;
    public string? ImapStatusMessage { get; set; }
    public DateTime? ImapCheckedAt { get; set; }

    public ConnectionStatus SmtpStatus { get; set; } = ConnectionStatus.Unknown;
    public string? SmtpStatusMessage { get; set; }
    public DateTime? SmtpCheckedAt { get; set; }

    /// <summary>Hvornår overvågningen sidst hentede mails uden fejl.</summary>
    public DateTime? LastSyncedAt { get; set; }

    /// <summary>De mapper, der overvåges, i den rækkefølge, de blev skrevet. Ejes af postkassen (repositories.md regel 4).</summary>
    public List<MailboxFolder> Folders { get; set; } = [];
}
