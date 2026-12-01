using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Account;

public class LoginAccountViewModel
{
    [Required(ErrorMessage = "Skriv dit brugernavn.")]
    [Display(Name = "Brugernavn")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv din adgangskode.")]
    [DataType(DataType.Password)]
    [Display(Name = "Adgangskode")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Husk mig")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }

    /// <summary>Vis linket Glemt adgangskode? (PasswordReset:PublicBaseUrl er sat, step 20).</summary>
    public bool ForgotPasswordAvailable { get; set; }

    /// <summary>Beskeden efter en ny adgangskode med Glemt adgangskode?.</summary>
    public string? Message { get; set; }
}
