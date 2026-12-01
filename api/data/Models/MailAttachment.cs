namespace api.Data.Models;

/// <summary>
/// En vedhæftning i en hentet mail (step 20): kun navn, type og størrelse. Selve filen hentes fra serveren, når brugeren beder om den, og
/// åbnes aldrig på serveren. Ordinal er nummeret blandt mailens vedhæftninger (MimeMessage.Attachments). Ejes af mailen.
/// </summary>
public class MailAttachment : EntityBase
{
    public Guid MailMessageId { get; set; }
    public int Ordinal { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
}
