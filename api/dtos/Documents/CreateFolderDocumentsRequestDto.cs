using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Documents;

public class CreateFolderDocumentsRequestDto
{
    public Guid ParentId { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;
}
