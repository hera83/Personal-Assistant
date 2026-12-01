namespace web.Infrastructure.Logging;

/// <summary>
/// Adgangsloggen: én fast message template i både api og web, så hændelserne kan findes ens.
/// AuditTarget er kun en type og et id (fx "User:&lt;id&gt;"), aldrig navne, mailadresser, indhold eller secrets.
/// Et mislykket login logges uden brugernavn (logging.md regel 5).
/// </summary>
public static class AuditLog
{
    public const string Template = "Audit {AuditAction} {AuditTarget} by {UserId}";

    public static void LogAudit(this ILogger logger, string action, string target, string userId) =>
        logger.LogInformation(Template, action, target, userId);
}
