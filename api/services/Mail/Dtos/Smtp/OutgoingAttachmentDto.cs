namespace api.Services.Mail.Dtos.Smtp;

/// <summary>En vedhæftning til en mail, der sendes. Content læses, når mailen sendes, og lukkes af kalderen.</summary>
public class OutgoingAttachmentDto
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public Stream Content { get; set; } = Stream.Null;
}
