using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Account;

/// <summary>Glemt adgangskode? (step 20): e-mailen og om siden kan sende et link.</summary>
public class ForgotPasswordAccountViewModel
{
    [Required(ErrorMessage = "Skriv din e-mail.")]
    [EmailAddress(ErrorMessage = "Skriv en gyldig e-mail.")]
    [StringLength(254, ErrorMessage = "E-mailen må højst være {1} tegn.")]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Kan der sendes mails (PasswordReset:PublicBaseUrl og Systemets afsender i api)?</summary>
    public bool Available { get; set; }

    /// <summary>Anmodningen er modtaget. Samme besked, uanset om e-mailen hører til en bruger.</summary>
    public bool Sent { get; set; }
}
