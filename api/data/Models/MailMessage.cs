namespace api.Data.Models;

/// <summary>
/// En mail, der er hentet fra postkassen (step 20): afsender, modtagere, emne, dato, tekst, HTML og listen over vedhæftninger, som ejes af mailen.
/// Vedhæftningerne selv hentes først fra serveren, når brugeren beder om dem. Mailen findes, så længe den findes på serveren, og den er søgbar
/// i FTS5-tabellen MailMessageSearch. Bruger-ejet: UserId er postkassens ejer, da mailen blev hentet.
/// </summary>
public class MailMessage : EntityBase
{
    public Guid UserId { get; set; }
    public Guid MailboxId { get; set; }

    /// <summary>Mappen på serveren, fx "INBOX".</summary>
    public string Folder { get; set; } = string.Empty;

    public long UidValidity { get; set; }
    public long Uid { get; set; }

    /// <summary>Headeren Message-ID uden &lt;&gt;, til svar (In-Reply-To og References).</summary>
    public string? InternetMessageId { get; set; }

    /// <summary>Headeren References (msg-id'er adskilt af mellemrum) til svar i samme tråd.</summary>
    public string? ReferencesHeader { get; set; }

    public string FromName { get; set; } = string.Empty;
    public string FromAddress { get; set; } = string.Empty;

    /// <summary>Første adresse i Reply-To, hvis afsenderen vil have svar et andet sted hen.</summary>
    public string? ReplyToAddress { get; set; }

    /// <summary>Modtagerne som "Navn &lt;adresse&gt;" eller "adresse" (JSON-kolonner).</summary>
    public List<string> To { get; set; } = [];

    public List<string> Cc { get; set; } = [];

    public string Subject { get; set; } = string.Empty;

    /// <summary>Headeren Date i UTC, ellers tidspunktet, serveren modtog mailen.</summary>
    public DateTime SentAt { get; set; }

    /// <summary>Teksten, også fra en mail kun med HTML. Den læser sprogmodellen og søgningen.</summary>
    public string TextBody { get; set; } = string.Empty;

    /// <summary>HTML som afsenderen skrev den. Vises kun renset og uden eksterne billeder i web.</summary>
    public string? HtmlBody { get; set; }

    /// <summary>Starten af teksten på én linje til listen.</summary>
    public string Snippet { get; set; } = string.Empty;

    public bool IsRead { get; set; }

    public long SizeBytes { get; set; }

    /// <summary>Mailen var for stor til at blive hentet: kun headerne er hentet.</summary>
    public bool IsPartial { get; set; }

    public List<MailAttachment> Attachments { get; set; } = [];
}
