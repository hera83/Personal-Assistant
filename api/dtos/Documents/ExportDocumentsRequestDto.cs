using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Documents;

public class ExportDocumentsRequestDto
{
    /// <summary>Formatet: docx (Word), xlsx (Excel) eller pdf.</summary>
    [Required(ErrorMessage = "Vælg formatet: docx, xlsx eller pdf.")]
    [AllowedValues("docx", "xlsx", "pdf", ErrorMessage = "Formatet skal være docx, xlsx eller pdf.")]
    public string Format { get; set; } = string.Empty;
}
