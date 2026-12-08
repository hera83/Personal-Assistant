using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.People;

/// <summary>Tilføj teknisk note på personens side (step 80): et tip til assistenten, fx et id i en tjeneste.</summary>
public class AddTechnicalNotePeopleViewModel
{
    [Required(ErrorMessage = "Skriv den tekniske note.")]
    [StringLength(1000, ErrorMessage = "En teknisk note må højst være {1} tegn.")]
    [Display(Name = "Ny teknisk note")]
    public string Text { get; set; } = string.Empty;
}
