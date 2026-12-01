namespace web.Services.AssistantApi.Dtos.Mail;

/// <summary>En vedhæftning fra api, som streames videre til browseren. Content lukker forbindelsen til api, når den lukkes.</summary>
public class MailAttachmentDownloadDto
{
    public Stream Content { get; set; } = Stream.Null;
    public string FileName { get; set; } = string.Empty;
}
