namespace api.Services.Mail.Dtos.Imap;

/// <summary>Test forbindelse for IMAP: mapperne på serveren, om serveren kan IDLE, og hvilke mapper der er papirkurv og Sendt.</summary>
public class ImapTestResultDto
{
    public List<string> Folders { get; set; } = [];
    public bool SupportsIdle { get; set; }
    public string? TrashFolder { get; set; }
    public string? SentFolder { get; set; }
}
