using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Users;

public class EditUsersViewModel
{
    /// <summary>Kun til visning. Brugernavnet kan ikke ændres.</summary>
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv et navn.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Navn")]
    public string DisplayName { get; set; } = string.Empty;

    [Display(Name = "Administrator")]
    public bool IsAdmin { get; set; }

    [Display(Name = "Aktiv")]
    public bool IsActive { get; set; }

    [EmailAddress(ErrorMessage = "Skriv en gyldig e-mail.")]
    [StringLength(254, ErrorMessage = "E-mailen må højst være {1} tegn.")]
    [Display(Name = "E-mail (valgfri)")]
    public string? Email { get; set; }
}
