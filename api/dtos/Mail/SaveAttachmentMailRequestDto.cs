using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Mail;

public class SaveAttachmentMailRequestDto
{
    [Required]
    public Guid AttachmentId { get; set; }

    /// <summary>Mappen i dokumenterne, fx "Dokumenthotel/Projekter". Tom: Dokumenthotel/Mail. Mapper, der mangler, oprettes.</summary>
    [StringLength(1000)]
    public string? Folder { get; set; }
}
