namespace api.Infrastructure.Authentication;

public static class AuthorizationPolicies
{
    public const string MasterKeyOnly = "MasterKeyOnly";

    /// <summary>Kaldet er på vegne af en bruger (x-user-id fra en nøgle med CanActOnBehalfOfUsers).</summary>
    public const string UserContext = "UserContext";

    /// <summary>Kaldet er på vegne af en administrator (bruger-kontekst og rollen Admin).</summary>
    public const string AdminUser = "AdminUser";

    /// <summary>Kaldet er fra den betroede klient (en nøgle med CanActOnBehalfOfUsers), også uden bruger-kontekst, fx systemets mails (step 20).</summary>
    public const string TrustedClient = "TrustedClient";
}
