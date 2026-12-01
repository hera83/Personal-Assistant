namespace web.Repositories.Users.Dtos;

public class UpdateUserDto
{
    public string DisplayName { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
    public bool IsActive { get; set; }

    /// <summary>E-mailen til Glemt adgangskode? (step 20), eller null.</summary>
    public string? Email { get; set; }
}
