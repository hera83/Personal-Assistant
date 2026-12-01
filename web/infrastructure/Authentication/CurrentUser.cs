namespace web.Infrastructure.Authentication;

/// <summary>
/// Den indloggede bruger i det aktuelle request (scoped). Bruges af services/AssistantApi/ til at sende x-user-id og
/// x-user-role til api, så controllere og managers ikke skal sende brugeren med i hvert kald.
/// </summary>
public class CurrentUser(IHttpContextAccessor httpContextAccessor)
{
    public Guid? Id => httpContextAccessor.HttpContext?.User is { Identity.IsAuthenticated: true } user
        ? UserPrincipalFactory.GetUserId(user)
        : null;

    public bool IsAdmin => httpContextAccessor.HttpContext?.User.IsInRole(UserClaimTypes.AdminRole) == true;
}
