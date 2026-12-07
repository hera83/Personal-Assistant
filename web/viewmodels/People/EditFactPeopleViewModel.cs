using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.People;

/// <summary>Ret en oplysning om en person.</summary>
public class EditFactPeopleViewModel
{
    public Guid Id { get; set; }
    public Guid FactId { get; set; }
    public string PersonName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv oplysningen.")]
    [StringLength(1000, ErrorMessage = "Oplysningen må højst være {1} tegn.")]
    [Display(Name = "Oplysning")]
    public string Text { get; set; } = string.Empty;
}
