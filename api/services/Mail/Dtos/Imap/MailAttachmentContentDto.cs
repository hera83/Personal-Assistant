namespace api.Services.Mail.Dtos.Imap;

/// <summary>En vedhæftning hentet fra serveren. Content er en MemoryStream ved position 0, som kalderen lukker.</summary>
public sealed class MailAttachmentContentDto : IDisposable
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public MemoryStream Content { get; set; } = new();

    public void Dispose() => Content.Dispose();
}
