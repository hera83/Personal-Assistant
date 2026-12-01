namespace api.Dtos.Mail;

public class SaveAttachmentMailResponseDto
{
    public Guid FileId { get; set; }
    public string Path { get; set; } = string.Empty;
}
