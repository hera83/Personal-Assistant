using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Mail;

public class DownloadAttachmentMailRequestDto
{
    [Required]
    public Guid AttachmentId { get; set; }
}
