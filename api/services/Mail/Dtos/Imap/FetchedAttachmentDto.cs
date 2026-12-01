namespace api.Services.Mail.Dtos.Imap;

/// <summary>En vedhæftning i en hentet mail: nummeret blandt mailens vedhæftninger, navnet, typen og den afkodede størrelse.</summary>
public class FetchedAttachmentDto
{
    public int Ordinal { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
}
