namespace web.Infrastructure.Authentication;

public static class UserClaimTypes
{
    public const string DisplayName = "display_name";
    public const string SecurityStamp = "security_stamp";

    /// <summary>Brugerens e-mail (step 20), til Svar-til, når brugeren deler noget fra Systemets afsender. Kun når den er sat.</summary>
    public const string Email = "email";

    public const string AdminRole = "Admin";
}
