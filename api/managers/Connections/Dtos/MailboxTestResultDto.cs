namespace api.Managers.Connections.Dtos;

/// <summary>
/// Test forbindelse for postkassen (step 20): IMAP og SMTP hver for sig, mapperne på serveren og de mapper, der bruges som papirkurv og Sendt.
/// En fejl i den ene forhindrer ikke testen af den anden.
/// </summary>
public class MailboxTestResultDto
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
