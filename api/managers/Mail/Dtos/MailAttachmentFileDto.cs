namespace api.Managers.Mail.Dtos;

/// <summary>En vedhæftning hentet fra serveren til download. Content lukkes af kalderen.</summary>
public sealed class MailAttachmentFileDto : IDisposable
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public Stream Content { get; set; } = Stream.Null;
    public long Length { get; set; }

    public void Dispose() => Content.Dispose();
}
