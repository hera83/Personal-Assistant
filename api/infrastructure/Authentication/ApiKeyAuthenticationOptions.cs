using Microsoft.AspNetCore.Authentication;

namespace api.Infrastructure.Authentication;

public class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions
{
    public const string Scheme = "ApiKey";
    public const string HeaderName = "x-api-key";

    /// <summary>Brugerens id. Læses kun fra nøgler med CanActOnBehalfOfUsers (web/.claude og api/.claude/CLAUDE.md).</summary>
    public const string UserIdHeaderName = "x-user-id";

    /// <summary>Brugerens rolle: "Admin" eller "User". Læses kun sammen med x-user-id.</summary>
    public const string UserRoleHeaderName = "x-user-role";
}
