using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Documents;

/// <summary>En ny tekstfil (.md, .txt eller .csv).</summary>
public class CreateFileDocumentsRequestDto
{
    public Guid FolderId { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required(AllowEmptyStrings = true)]
    [StringLength(1_000_000)]
    public string Content { get; set; } = string.Empty;
}
