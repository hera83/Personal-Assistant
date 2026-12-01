namespace web.ViewModels.Mail;

public class MailRowViewModel
{
    public Guid Id { get; set; }
    public string From { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Snippet { get; set; } = string.Empty;
    public string TimeText { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public int AttachmentCount { get; set; }
}
