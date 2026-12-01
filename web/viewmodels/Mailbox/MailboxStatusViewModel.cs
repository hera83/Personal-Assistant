namespace web.ViewModels.Mailbox;

/// <summary>Den seneste status for IMAP eller SMTP på dansk med mærkets farve.</summary>
public class MailboxStatusViewModel
{
    public string Label { get; set; } = "Ikke tjekket";
    public string BadgeClass { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string? CheckedText { get; set; }
}
