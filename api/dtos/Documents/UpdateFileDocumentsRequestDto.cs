using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Documents;

/// <summary>Omdøb eller flyt filen: mappen og det nye navn.</summary>
public class UpdateFileDocumentsRequestDto
{
    public Guid FolderId { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;
}
