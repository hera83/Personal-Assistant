namespace web.Repositories.PasswordResetTokens.Dtos;

public class CreatePasswordResetTokenDto
{
    public Guid UserId { get; set; }

    /// <summary>SHA-256 af tokenet som hex med små bogstaver. Tokenet selv gemmes aldrig.</summary>
    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }
}
