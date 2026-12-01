using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Documents;

/// <summary>Omdøb eller flyt mappen: den nye overmappe og det nye navn.</summary>
public class UpdateFolderDocumentsRequestDto
{
    public Guid ParentId { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;
}
