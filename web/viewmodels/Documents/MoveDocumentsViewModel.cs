using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Documents;

/// <summary>Omdøb eller flyt en fil eller en mappe. Kind er file eller folder.</summary>
public class MoveDocumentsViewModel
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string CurrentPath { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv et navn.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Navn")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Mappe")]
    public Guid TargetFolderId { get; set; }

    public List<FolderOptionViewModel> Folders { get; set; } = [];
}
