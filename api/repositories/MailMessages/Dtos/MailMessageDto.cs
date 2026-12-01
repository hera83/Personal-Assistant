namespace api.Repositories.MailMessages.Dtos;

/// <summary>En hentet mail med tekst, HTML og vedhæftninger.</summary>
public class MailMessageDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid MailboxId { get; set; }
    public string Folder { get; set; } = string.Empty;
    public long UidValidity { get; set; }
    public long Uid { get; set; }
    public string? InternetMessageId { get; set; }
    public string? ReferencesHeader { get; set; }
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
    public List<MailAttachmentDto> Attachments { get; set; } = [];
    public DateTime CreatedAt { get; set; }
}
