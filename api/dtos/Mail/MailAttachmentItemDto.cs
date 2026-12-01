namespace api.Dtos.Mail;

public class MailAttachmentItemDto
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }

    /// <summary>Kan vedhæftningen gemmes i Dokumenter (typen og størrelsen)?</summary>
    public bool CanSaveToDocuments { get; set; }
}
