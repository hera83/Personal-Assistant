namespace api.Repositories.MailMessages.Dtos;

/// <summary>En vedhæftning i en mail: navn, type og størrelse. Ordinal er nummeret blandt mailens vedhæftninger på serveren.</summary>
public class MailAttachmentDto
{
    public Guid Id { get; set; }
    public int Ordinal { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
}
