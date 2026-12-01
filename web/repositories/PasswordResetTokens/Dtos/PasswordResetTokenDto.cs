namespace web.Repositories.PasswordResetTokens.Dtos;

/// <summary>Et gyldigt token til at nulstille en adgangskode: hvem det gælder, og hvornår det udløber. Aldrig selve tokenet.</summary>
public class PasswordResetTokenDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public DateTime ExpiresAt { get; set; }
}
