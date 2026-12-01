using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Documents;

/// <summary>Editoren til en tekstfil. ExpectedVersion afviser gemningen, hvis filen er ændret, siden den blev åbnet.</summary>
public class EditDocumentsViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;

    [StringLength(1_000_000, ErrorMessage = "Teksten må højst være 1.000.000 tegn.")]
    [Display(Name = "Indhold")]
    public string Content { get; set; } = string.Empty;

    public int ExpectedVersion { get; set; }
}
