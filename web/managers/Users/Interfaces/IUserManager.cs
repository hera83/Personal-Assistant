using web.Managers.Users.Dtos;

namespace web.Managers.Users.Interfaces;

public interface IUserManager
{
    /// <summary>Sletter brugerens data i api og derefter brugeren i web.</summary>
    Task<DeleteUserResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Er PasswordReset:PublicBaseUrl sat, så login-siden kan tilbyde Glemt adgangskode? (kalder ikke api).</summary>
    bool IsPasswordResetConfigured();

    /// <summary>Kan der sendes en mail til Glemt adgangskode? (konfigureret, og api har en Systemets afsender).</summary>
    Task<bool> CanSendPasswordResetAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Sender et link til at nulstille adgangskoden, når e-mailen hører til en aktiv bruger, og der ikke er sendt et for nylig. Kaldes af
    /// PasswordResetMailWorker. Returnerer, om der blev sendt en mail.
    /// </summary>
    Task<bool> SendPasswordResetAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>Er linket stadig gyldigt (hverken brugt eller udløbet)?</summary>
    Task<bool> IsPasswordResetValidAsync(string? token, CancellationToken cancellationToken = default);

    /// <summary>Sætter den nye adgangskode og bruger linket, så det ikke virker igen.</summary>
    Task<ResetPasswordResult> ResetPasswordAsync(string? token, string newPassword, CancellationToken cancellationToken = default);
}
