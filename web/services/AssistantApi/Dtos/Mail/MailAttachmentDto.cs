namespace web.Services.AssistantApi.Dtos.Mail;

public class MailAttachmentDto
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public bool CanSaveToDocuments { get; set; }
}
