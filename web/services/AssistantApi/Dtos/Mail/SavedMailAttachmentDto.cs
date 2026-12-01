namespace web.Services.AssistantApi.Dtos.Mail;

public class SavedMailAttachmentDto
{
    public Guid FileId { get; set; }
    public string Path { get; set; } = string.Empty;
}
