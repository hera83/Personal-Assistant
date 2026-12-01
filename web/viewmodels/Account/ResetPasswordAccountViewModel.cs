using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Account;

/// <summary>Vælg en ny adgangskode med linket fra Glemt adgangskode? (step 20). Tokenet ligger i TempData og aldrig i formularen.</summary>
public class ResetPasswordAccountViewModel
{
    /// <summary>Er linket gyldigt? Ellers viser siden, at det er brugt eller udløbet.</summary>
    public bool Valid { get; set; }

    [Required(ErrorMessage = "Skriv en ny adgangskode.")]
    [StringLength(200, MinimumLength = 12, ErrorMessage = "Adgangskoden skal være mindst {2} tegn.")]
    [DataType(DataType.Password)]
    [Display(Name = "Ny adgangskode")]
    public string NewPassword { get; set; } = string.Empty;

    [Compare(nameof(NewPassword), ErrorMessage = "De to adgangskoder er ikke ens.")]
    [DataType(DataType.Password)]
    [Display(Name = "Gentag ny adgangskode")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
