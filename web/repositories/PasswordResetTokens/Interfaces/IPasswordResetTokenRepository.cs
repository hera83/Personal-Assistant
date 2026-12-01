using web.Repositories.PasswordResetTokens.Dtos;

namespace web.Repositories.PasswordResetTokens.Interfaces;

/// <summary>Engangs-tokens til Glemt adgangskode? (Documents/PasswordResetTokens.md).</summary>
public interface IPasswordResetTokenRepository
{
    Task<PasswordResetTokenDto> CreateAsync(CreatePasswordResetTokenDto dto, CancellationToken cancellationToken = default);

    /// <summary>Tokenet med hashet, når det ikke er brugt og ikke er udløbet, ellers null.</summary>
    Task<PasswordResetTokenDto?> GetValidAsync(string tokenHash, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Markerer tokenet som brugt, kun hvis det stadig er gyldigt. false, hvis det allerede er brugt eller udløbet.</summary>
    Task<bool> UseAsync(Guid id, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Alle brugerens ubrugte tokens gøres ugyldige (efter en ny adgangskode).</summary>
    Task<int> InvalidateAllForUserAsync(Guid userId, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Har brugeren fået et token siden sinceUtc? Så sendes der ikke flere mails lige nu.</summary>
    Task<bool> AnyCreatedSinceAsync(Guid userId, DateTime sinceUtc, CancellationToken cancellationToken = default);

    /// <summary>Sletter tokens, der er udløbet eller brugt før beforeUtc.</summary>
    Task<int> DeleteExpiredAsync(DateTime beforeUtc, CancellationToken cancellationToken = default);
}
