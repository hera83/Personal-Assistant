namespace api.Services.Mail.Dtos.Imap;

/// <summary>En mail hentet fra serveren og læst med MimeKit. Teksten findes også for en mail kun med HTML.</summary>
public class FetchedMailDto
{
    public long Uid { get; set; }
    public bool IsSeen { get; set; }
    public long SizeBytes { get; set; }

    /// <summary>Mailen var større end Mail:MaxMessageBytes: kun headerne er hentet, og der er ingen tekst og ingen vedhæftninger.</summary>
    public bool IsPartial { get; set; }

    public string? MessageId { get; set; }

    /// <summary>References som msg-id'er uden &lt;&gt; adskilt af mellemrum.</summary>
    public string? References { get; set; }

    public string FromName { get; set; } = string.Empty;
    public string FromAddress { get; set; } = string.Empty;
    public string? ReplyToAddress { get; set; }
    public List<string> To { get; set; } = [];
    public List<string> Cc { get; set; } = [];
    public string Subject { get; set; } = string.Empty;
    public DateTime SentAtUtc { get; set; }
    public string TextBody { get; set; } = string.Empty;
    public string? HtmlBody { get; set; }
    public List<FetchedAttachmentDto> Attachments { get; set; } = [];
}
