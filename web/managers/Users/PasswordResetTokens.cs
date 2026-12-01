using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using web.Repositories.Users.Dtos;

namespace web.Managers.Users;

/// <summary>
/// Tokens og mailen til Glemt adgangskode? (step 20, ren hjælper): 32 tilfældige bytes som base64url, gemt som SHA-256, gyldige i 30 minutter, og
/// linket bygget ud fra PasswordReset:PublicBaseUrl, så det altid er den adresse, brugerne kender, også bag reverse proxyen.
/// </summary>
public static partial class PasswordResetTokens
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    /// <summary>Så længe går der mindst mellem to mails til samme bruger, så ingen kan fylde postkassen med mails.</summary>
    public static readonly TimeSpan MinimumInterval = TimeSpan.FromMinutes(2);

    public static string NewToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    /// <summary>Ligner det et token (43 tegn base64url)? Andet slås aldrig op.</summary>
    public static bool LooksValid(string? token) => token is not null && TokenPattern().IsMatch(token);

    /// <summary>En http- eller https-adresse uden sti, query og fragment, fx https://assistent.example.dk.</summary>
    public static bool IsValidBaseUrl(string? baseUrl) =>
        Uri.TryCreate(baseUrl?.Trim(), UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" && string.IsNullOrEmpty(uri.Query) &&
        string.IsNullOrEmpty(uri.Fragment) && string.IsNullOrEmpty(uri.UserInfo);

    public static string Link(string baseUrl, string token) => $"{baseUrl.Trim().TrimEnd('/')}/Account/ResetPassword?token={Uri.EscapeDataString(token)}";

    public static (string Subject, string Body) Mail(UserDto user, string link) => (
        "Nulstil din adgangskode til Personlig assistent",
        $"""
        Hej {user.DisplayName}

        Der er bedt om at nulstille adgangskoden til Personlig assistent for brugeren {user.UserName}.

        Åbn linket inden for {Lifetime.TotalMinutes:0} minutter for at vælge en ny adgangskode:
        {link}

        Linket virker kun én gang. Har du ikke bedt om det, kan du se bort fra mailen. Din adgangskode er ikke ændret.
        """.ReplaceLineEndings("\n"));

    [GeneratedRegex("^[A-Za-z0-9_-]{43}$")]
    private static partial Regex TokenPattern();
}
