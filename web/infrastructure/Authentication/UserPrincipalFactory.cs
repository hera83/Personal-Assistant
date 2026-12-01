using System.Security.Claims;
using web.Repositories.Users.Dtos;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace web.Infrastructure.Authentication;

public static class UserPrincipalFactory
{
    public static ClaimsPrincipal Create(UserDto user)
    {
        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName),
            new(UserClaimTypes.DisplayName, user.DisplayName),
            new(UserClaimTypes.SecurityStamp, user.SecurityStamp.ToString())
        ];

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            claims.Add(new Claim(UserClaimTypes.Email, user.Email));
        }

        if (user.IsAdmin)
        {
            claims.Add(new Claim(ClaimTypes.Role, UserClaimTypes.AdminRole));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    public static Guid? GetUserId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
