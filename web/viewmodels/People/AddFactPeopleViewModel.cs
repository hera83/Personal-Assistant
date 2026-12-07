using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.People;

/// <summary>Tilføj oplysning på personens side.</summary>
public class AddFactPeopleViewModel
{
    [Required(ErrorMessage = "Skriv oplysningen.")]
    [StringLength(1000, ErrorMessage = "Oplysningen må højst være {1} tegn.")]
    [Display(Name = "Ny oplysning")]
    public string Text { get; set; } = string.Empty;
}
