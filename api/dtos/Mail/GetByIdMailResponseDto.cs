namespace api.Dtos.Mail;

/// <summary>En mail med tekst og HTML. HTML'en er afsenderens og skal renses, før den vises (web gør det med DOMPurify uden billeder).</summary>
public class GetByIdMailResponseDto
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
    public List<MailAttachmentItemDto> Attachments { get; set; } = [];
}
