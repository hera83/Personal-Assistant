namespace web.Data.Models;

/// <summary>
/// Et engangs-token til Glemt adgangskode? (step 20). Kun SHA-256 af tokenet gemmes, så en kopi af databasen ikke giver nogen et link, der virker.
/// Det udløber efter 30 minutter og kan kun bruges én gang (UsedAt).
/// </summary>
public class PasswordResetToken : EntityBase
{
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
}
