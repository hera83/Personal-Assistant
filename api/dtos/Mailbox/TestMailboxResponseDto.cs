namespace api.Dtos.Mailbox;

/// <summary>Test forbindelse for IMAP og SMTP hver for sig, mapperne på serveren og papirkurven og Sendt.</summary>
public class TestMailboxResponseDto
{
    public bool ImapOk { get; set; }
    public string ImapMessage { get; set; } = string.Empty;
    public bool SmtpOk { get; set; }
    public string SmtpMessage { get; set; } = string.Empty;
    public List<string> Folders { get; set; } = [];
    public string? TrashFolder { get; set; }
    public string? SentFolder { get; set; }
    public bool SupportsIdle { get; set; }
    public DateTime CheckedAt { get; set; }
}
