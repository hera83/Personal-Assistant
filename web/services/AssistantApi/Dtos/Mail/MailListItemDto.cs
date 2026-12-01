namespace web.Services.AssistantApi.Dtos.Mail;

public class MailListItemDto
{
    public Guid Id { get; set; }
    public string FromName { get; set; } = string.Empty;
    public string FromAddress { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public string Snippet { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public int AttachmentCount { get; set; }
    public bool IsPartial { get; set; }
}
