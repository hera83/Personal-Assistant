using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Users;

public class CreateUsersViewModel
{
    [Required(ErrorMessage = "Skriv et brugernavn.")]
    [StringLength(100, ErrorMessage = "Brugernavnet må højst være {1} tegn.")]
    [Display(Name = "Brugernavn")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv et navn.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Navn")]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv en adgangskode.")]
    [StringLength(200, MinimumLength = 12, ErrorMessage = "Adgangskoden skal være mindst {2} tegn.")]
    [DataType(DataType.Password)]
    [Display(Name = "Adgangskode")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Administrator")]
    public bool IsAdmin { get; set; }

    [EmailAddress(ErrorMessage = "Skriv en gyldig e-mail.")]
    [StringLength(254, ErrorMessage = "E-mailen må højst være {1} tegn.")]
    [Display(Name = "E-mail (valgfri)")]
    public string? Email { get; set; }
}
