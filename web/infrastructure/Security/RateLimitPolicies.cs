namespace web.Infrastructure.Security;

/// <summary>Navnene på rate limiting-policies. De registreres i AddRateLimiter i Program.cs.</summary>
public static class RateLimitPolicies
{
    /// <summary>Loginforsøg pr. IP-adresse (RateLimiting:LoginPermitPerMinute, standard 10).</summary>
    public const string Login = "Login";
}
