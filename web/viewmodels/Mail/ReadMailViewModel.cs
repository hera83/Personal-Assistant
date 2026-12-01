namespace web.ViewModels.Mail;

/// <summary>En mail. HtmlBody er afsenderens HTML, som js/mail.js viser renset og uden billeder. Uden JavaScript vises teksten.</summary>
public class ReadMailViewModel
{
    public Guid Id { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty;
    public string? ReplyTo { get; set; }
    public string To { get; set; } = string.Empty;
    public string? Cc { get; set; }
    public string TimeText { get; set; } = string.Empty;
    public string TextBody { get; set; } = string.Empty;
    public string? HtmlBody { get; set; }
    public bool IsPartial { get; set; }
    public List<MailAttachmentViewModel> Attachments { get; set; } = [];
    public string? Message { get; set; }
    public string? Error { get; set; }
}
