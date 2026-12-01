namespace web.Services.AssistantApi.Dtos.Mail;

/// <summary>En mail fra api. HtmlBody er afsenderens HTML og vises kun renset (js/mail.js).</summary>
public class MailDto
{
    public Guid Id { get; set; }
    public string FromName { get; set; } = string.Empty;
    public string FromAddress { get; set; } = string.Empty;
    public string? ReplyToAddress { get; set; }
    public List<string> To { get; set; } = [];
    public List<string> Cc { get; set; } = [];
    public string Subject { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public string TextBody { get; set; } = string.Empty;
    public string? HtmlBody { get; set; }
    public bool IsRead { get; set; }
    public long SizeBytes { get; set; }
    public bool IsPartial { get; set; }
    public string Folder { get; set; } = string.Empty;
    public List<MailAttachmentDto> Attachments { get; set; } = [];
}
