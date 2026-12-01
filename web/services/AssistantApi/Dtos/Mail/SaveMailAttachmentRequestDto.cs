namespace web.Services.AssistantApi.Dtos.Mail;

public class SaveMailAttachmentRequestDto
{
    public Guid AttachmentId { get; set; }

    /// <summary>Mappen i dokumenterne. Tom: Dokumenthotel/Mail.</summary>
    public string? Folder { get; set; }
}
