using System.Security.Claims;

namespace api.Infrastructure.Authentication;

/// <summary>
/// Læser bruger-konteksten fra kaldet: bruger-id og rolle fra x-user-id og x-user-role (kun fra nøgler, der må handle på vegne af brugere).
/// Alle bruger-ejede data har UserId, og repositories filtrerer altid på det id, controllerne får herfra (api/.claude/CLAUDE.md).
/// </summary>
public static class UserContext
{
    public static Guid? GetUserId(ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(ApiKeyClaimTypes.UserId), out var id) ? id : null;

    /// <summary>Bruger-id'et på endpoints med policyen UserContext eller AdminUser, hvor det altid findes.</summary>
    public static Guid RequireUserId(ClaimsPrincipal user) =>
        GetUserId(user) ?? throw new InvalidOperationException($"Endpointet kræver policyen {AuthorizationPolicies.UserContext}.");

    public static bool IsAdmin(ClaimsPrincipal user) =>
        GetUserId(user) is not null && user.IsInRole(ApiKeyClaimTypes.AdminRole);

    /// <summary>Hvem kalder: bruger-id'et, ellers "master" eller "key:&lt;id&gt;". Bruges i adgangsloggen.</summary>
    public static string Describe(ClaimsPrincipal user) =>
        GetUserId(user)?.ToString()
        ?? (user.FindFirstValue(ApiKeyClaimTypes.KeyType) == ApiKeyClaimTypes.Master
            ? ApiKeyClaimTypes.Master
            : "key:" + user.FindFirstValue(ApiKeyClaimTypes.KeyId));
}
