namespace api.Repositories.MailMessages.Dtos;

public class CreateMailAttachmentDto
{
    public int Ordinal { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
}
