namespace api.Repositories.MailMessages.Dtos;

/// <summary>En mail i listen og i søgningen: uden tekst og HTML, kun starten af teksten.</summary>
public class MailMessageListItemDto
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
