using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Documents;

/// <summary>Nyt indhold til en tekstfil. ExpectedVersion afviser gemningen, hvis filen er ændret imens.</summary>
public class UpdateFileContentDocumentsRequestDto
{
    [Required(AllowEmptyStrings = true)]
    [StringLength(1_000_000)]
    public string Content { get; set; } = string.Empty;

    public int? ExpectedVersion { get; set; }
}
