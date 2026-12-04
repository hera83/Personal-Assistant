using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Documents;

/// <summary>En ny Markdown-fil i en mappe (step 54: alle filer i dokumenterne er Markdown).</summary>
public class NewDocumentsViewModel
{
    public Guid FolderId { get; set; }
    public string FolderPath { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv et navn, fx Noter.md.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Navn")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1_000_000, ErrorMessage = "Teksten må højst være 1.000.000 tegn.")]
    [Display(Name = "Indhold")]
    public string Content { get; set; } = string.Empty;
}
