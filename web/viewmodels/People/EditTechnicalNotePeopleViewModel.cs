using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.People;

/// <summary>Ret en teknisk note om en person (step 80).</summary>
public class EditTechnicalNotePeopleViewModel
{
    public Guid Id { get; set; }
    public Guid NoteId { get; set; }
    public string PersonName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv den tekniske note.")]
    [StringLength(1000, ErrorMessage = "En teknisk note må højst være {1} tegn.")]
    [Display(Name = "Teknisk note")]
    public string Text { get; set; } = string.Empty;
}
