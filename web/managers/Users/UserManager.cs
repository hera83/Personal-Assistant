using web.Infrastructure.Logging;
using web.Managers.Users.Dtos;
using web.Managers.Users.Interfaces;
using web.Repositories.PasswordResetTokens.Dtos;
using web.Repositories.PasswordResetTokens.Interfaces;
using web.Repositories.Users.Interfaces;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.SystemMail;
using web.Services.AssistantApi.Interfaces;

namespace web.Managers.Users;

/// <summary>
/// Brugere på tværs af web og api: sletning (dataene i api først, så brugeren i web) og Glemt adgangskode? (step 20), som kombinerer brugerne,
/// engangs-tokens og systemets mails i api (hybrid-reglen).
/// </summary>
public class UserManager(
    IUserRepository userRepository,
    IAssistantApiService assistantApi,
    IPasswordResetTokenRepository resetTokens,
    IConfiguration configuration,
    TimeProvider time,
    ILogger<UserManager> logger) : IUserManager
{
    public async Task<DeleteUserResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (await userRepository.GetByIdAsync(id, cancellationToken) is null)
        {
            return DeleteUserResult.NotFound;
        }

        var data = await assistantApi.DeleteUserDataAsync(id, cancellationToken);
        if (data.Outcome == ApiOutcome.Forbidden)
        {
            return DeleteUserResult.Forbidden;
        }

        // NotFound fra api betyder, at der ingen data er. Brugeren kan stadig slettes.
        return await userRepository.DeleteAsync(id, cancellationToken) ? DeleteUserResult.Deleted : DeleteUserResult.NotFound;
    }

    public bool IsPasswordResetConfigured() => PasswordResetTokens.IsValidBaseUrl(configuration["PasswordReset:PublicBaseUrl"]);

    public async Task<bool> CanSendPasswordResetAsync(CancellationToken cancellationToken = default) =>
        IsPasswordResetConfigured() && (await assistantApi.GetSystemMailStatusAsync(cancellationToken)) is { IsSuccess: true, Value.Available: true };

    public async Task<bool> SendPasswordResetAsync(string email, CancellationToken cancellationToken = default)
    {
        if (!IsPasswordResetConfigured() || string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        var user = await userRepository.GetActiveByEmailAsync(email, cancellationToken);
        var now = time.GetUtcNow().UtcDateTime;
        if (user?.Email is null || await resetTokens.AnyCreatedSinceAsync(user.Id, now - PasswordResetTokens.MinimumInterval, cancellationToken))
        {
            return false;
        }

        await resetTokens.DeleteExpiredAsync(now.AddDays(-1), cancellationToken);
        var token = PasswordResetTokens.NewToken();
        await resetTokens.CreateAsync(new CreatePasswordResetTokenDto
        {
            UserId = user.Id,
            TokenHash = PasswordResetTokens.Hash(token),
            ExpiresAt = now + PasswordResetTokens.Lifetime
        }, cancellationToken);

        var (subject, body) = PasswordResetTokens.Mail(user, PasswordResetTokens.Link(configuration["PasswordReset:PublicBaseUrl"]!, token));
        var sent = await assistantApi.SendSystemMailAsync(new SendSystemMailRequestDto { To = user.Email, Subject = subject, Body = body }, cancellationToken);
        if (!sent.IsSuccess)
        {
            // Fx ingen Systemets afsender (409). Brugeren får samme besked som altid, så der logges kun udfaldet.
            logger.LogWarning("The password reset mail was not sent: {Outcome}", sent.Outcome);
            return false;
        }

        logger.LogAudit("PasswordResetRequested", $"User:{user.Id}", "-");
        return true;
    }

    public async Task<bool> IsPasswordResetValidAsync(string? token, CancellationToken cancellationToken = default) =>
        PasswordResetTokens.LooksValid(token) &&
        await resetTokens.GetValidAsync(PasswordResetTokens.Hash(token!), time.GetUtcNow().UtcDateTime, cancellationToken) is { } valid &&
        await userRepository.GetByIdAsync(valid.UserId, cancellationToken) is { IsActive: true };

    public async Task<ResetPasswordResult> ResetPasswordAsync(string? token, string newPassword, CancellationToken cancellationToken = default)
    {
        if (!PasswordResetTokens.LooksValid(token))
        {
            return ResetPasswordResult.InvalidToken;
        }

        var now = time.GetUtcNow().UtcDateTime;
        var valid = await resetTokens.GetValidAsync(PasswordResetTokens.Hash(token!), now, cancellationToken);
        var user = valid is null ? null : await userRepository.GetByIdAsync(valid.UserId, cancellationToken);

        // Tokenet bruges, før adgangskoden sættes, i én sætning, så det ikke kan bruges to gange samtidig.
        if (valid is null || user is not { IsActive: true } || !await resetTokens.UseAsync(valid.Id, now, cancellationToken))
        {
            return ResetPasswordResult.InvalidToken;
        }

        // Ny adgangskode giver en ny security stamp, så alle andre er logget ud (cookieauth.md regel 5).
        await userRepository.SetPasswordAsync(user.Id, newPassword, cancellationToken);
        await resetTokens.InvalidateAllForUserAsync(user.Id, now, cancellationToken);
        logger.LogAudit("PasswordReset", $"User:{user.Id}", "-");
        return ResetPasswordResult.Success;
    }
}
