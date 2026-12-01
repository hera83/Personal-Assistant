namespace api.Services.Mail.Dtos.Smtp;

/// <summary>En mail, der skal sendes. Adresserne er tjekket af kalderen. Teksten sendes som text/plain i UTF-8.</summary>
public class OutgoingMailDto
{
    /// <summary>Mailens id, som bliver Message-ID'ens første del (&lt;id@postkassens-domæne&gt;), så adgangsloggen kan nævne den uden modtagere.</summary>
    public Guid Id { get; set; }

    public List<string> To { get; set; } = [];
    public List<string> Cc { get; set; } = [];

    /// <summary>Svar skal gå hertil i stedet for til postkassen, fx brugerens egen adresse, når systemets afsender bruges til deling.</summary>
    public string? ReplyTo { get; set; }

    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;

    /// <summary>Svar på en mail: dens Message-ID uden &lt;&gt;.</summary>
    public string? InReplyTo { get; set; }

    /// <summary>Svar på en mail: dens References og dens Message-ID uden &lt;&gt;.</summary>
    public List<string> References { get; set; } = [];

    public List<OutgoingAttachmentDto> Attachments { get; set; } = [];

    /// <summary>Læg en kopi i serverens Sendt-mappe med IMAP, når mailen er sendt.</summary>
    public bool SaveToSent { get; set; }
}
