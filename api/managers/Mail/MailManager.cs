using System.Text.RegularExpressions;
using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.Connections;
using api.Infrastructure.Realtime;
using api.Managers.Mail.Dtos;
using api.Managers.Mail.Interfaces;
using api.Repositories.DocumentFiles.Interfaces;
using api.Repositories.DocumentFolders.Interfaces;
using api.Repositories.Mailboxes.Dtos;
using api.Repositories.Mailboxes.Interfaces;
using api.Repositories.MailMessages.Interfaces;
using api.Repositories.ModelRoles.Interfaces;
using api.Repositories.Notifications.Interfaces;
using api.Services.Mail.Dtos.Common;
using api.Services.Mail.Interfaces;

namespace api.Managers.Mail;

/// <summary>
/// Assistentens postkasse (step 20). Postkassen har en ejer: kun ejeren kan læse, slette og svare, og mails hentes kun for ejeren. Der sendes fra
/// ejerens postkasse, og fra Systemets afsender, når en bruger uden egen postkasse deler noget eller systemet sender en mail. Partial-filer:
/// .Sync (overvågningen), .Messages (læsning, sletning og vedhæftninger) og .Send (afsendelse og svar).
/// </summary>
public partial class MailManager(
    IMailboxRepository mailboxes,
    IMailMessageRepository messages,
    IMailService mail,
    INotificationRepository notifications,
    IDocumentFileRepository files,
    IDocumentFolderRepository folders,
    IModelRoleRepository modelRoles,
    AiAdapterFactory adapters,
    VoiceActivity voiceActivity,
    IConfiguration configuration,
    TimeProvider time,
    ILogger<MailManager> logger) : IMailManager
{
    public const int MaxFolders = 20;
    public const string DefaultFolder = "INBOX";

    private MailboxAccessDto? _access;
    private bool _accessLoaded;

    public async Task<MailStatusDto> GetStatusAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var mailbox = await mailboxes.GetAsync(cancellationToken);
        var owner = mailbox is { IsActive: true } && mailbox.OwnerUserId == userId;
        var system = mailbox is { IsActive: true, IsSystemSender: true };
        return new MailStatusDto
        {
            HasMailbox = owner,
            CanSend = owner || system,
            SystemSenderAvailable = system,
            Address = owner ? mailbox!.Address : null,
            ImapStatus = owner ? mailbox!.ImapStatus : null,
            ImapStatusMessage = owner ? mailbox!.ImapStatusMessage : null,
            LastSyncedAt = owner ? mailbox!.LastSyncedAt : null,
            UnreadCount = owner ? (await messages.GetPageAsync(userId, 0, 1, true, null, cancellationToken)).UnreadCount : 0
        };
    }

    public async Task<bool> HasMailboxAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await AccessAsync(cancellationToken) is { IsActive: true } access && access.OwnerUserId == userId;

    public Task<MailboxDto?> GetMailboxAsync(CancellationToken cancellationToken = default) => mailboxes.GetAsync(cancellationToken);

    public async Task<MailResultDto<MailboxDto>> SaveMailboxAsync(MailboxSettingsDto request, CancellationToken cancellationToken = default)
    {
        var existing = await mailboxes.GetAsync(cancellationToken);
        if (Validate(request, existing) is { } invalid)
        {
            return invalid;
        }

        var folderNames = request.Folders.Select(x => x.Trim()).Where(x => x.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        var saved = await mailboxes.SaveAsync(new SaveMailboxDto
        {
            Address = request.Address.Trim(),
            SenderName = request.SenderName.Trim(),
            UserName = request.UserName.Trim(),
            PasswordChange = request.PasswordChange,
            NewPassword = request.NewPassword,
            ImapHost = request.ImapHost.Trim().ToLowerInvariant(),
            ImapPort = request.ImapPort,
            ImapSecurity = request.ImapSecurity,
            SmtpHost = request.SmtpHost.Trim().ToLowerInvariant(),
            SmtpPort = request.SmtpPort,
            SmtpSecurity = request.SmtpSecurity,
            TimeoutSeconds = request.TimeoutSeconds,
            InitialSyncDays = request.InitialSyncDays,
            OwnerUserId = request.OwnerUserId,
            IsSystemSender = request.IsSystemSender,
            IsActive = request.IsActive,
            Folders = folderNames.Count == 0 ? [DefaultFolder] : folderNames
        }, cancellationToken);

        // Ny ejer eller en anden postkasse: de hentede mails hører til den gamle og slettes, og alt hentes forfra for den nye ejer.
        if (saved.SyncReset)
        {
            await messages.DeleteAllForMailboxAsync(saved.Mailbox.Id, cancellationToken);
        }

        foreach (var folder in saved.RemovedFolders)
        {
            await messages.DeleteFolderAsync(saved.Mailbox.Id, folder, cancellationToken);
        }

        _accessLoaded = false;
        return MailResultDto<MailboxDto>.Success(saved.Mailbox);
    }

    public async Task<bool> DeleteMailboxAsync(CancellationToken cancellationToken = default)
    {
        var mailbox = await mailboxes.GetAsync(cancellationToken);
        if (mailbox is null)
        {
            return false;
        }

        // Mails og søgeindekset først, så der ikke står rækker tilbage i MailMessageSearch (AddMailSearch har ingen trigger ved sletning).
        await messages.DeleteAllForMailboxAsync(mailbox.Id, cancellationToken);
        _accessLoaded = false;
        return await mailboxes.DeleteAsync(cancellationToken);
    }

    public async Task<bool> IsSystemSenderAvailableAsync(CancellationToken cancellationToken = default) =>
        await AccessAsync(cancellationToken) is { IsActive: true, IsSystemSender: true };

    /// <summary>Hvem der må bruge postkassen, hentet én gang pr. scope (værktøjerne spørger for hvert svar).</summary>
    private async Task<MailboxAccessDto?> AccessAsync(CancellationToken cancellationToken)
    {
        if (!_accessLoaded)
        {
            _access = await mailboxes.GetAccessAsync(cancellationToken);
            _accessLoaded = true;
        }

        return _access;
    }

    /// <summary>Forbindelsen, når brugeren ejer den aktive postkasse, ellers null.</summary>
    private async Task<MailboxConnectionDto?> OwnedConnectionAsync(Guid userId, CancellationToken cancellationToken) =>
        await mailboxes.GetConnectionAsync(cancellationToken) is { IsActive: true } connection && connection.OwnerUserId == userId ? connection : null;

    private static MailConnectionDto ToConnection(MailboxConnectionDto connection) => MailConnections.ToConnection(connection);

    private static MailResultDto<T> NoMailbox<T>() =>
        MailResultDto<T>.Fail(MailOutcome.NoMailbox, "Du har ingen postkasse. En administrator kan sætte assistentens postkasse op under Indstillinger → Postkasse.");

    private static MailResultDto<T> MailNotFound<T>() => MailResultDto<T>.Fail(MailOutcome.NotFound, "Mailen findes ikke.");

    private static MailResultDto<MailboxDto>? Validate(MailboxSettingsDto request, MailboxDto? existing)
    {
        static MailResultDto<MailboxDto> Invalid(string field, string error) => MailResultDto<MailboxDto>.Fail(MailOutcome.Invalid, error, field);

        if (!MailAddresses.IsValid(request.Address?.Trim()))
        {
            return Invalid(nameof(request.Address), "Skriv postkassens mailadresse, fx assistent@example.dk.");
        }

        if (request.SenderName.Length > 200 || request.SenderName.Any(char.IsControl))
        {
            return Invalid(nameof(request.SenderName), "Afsendernavnet må højst være 200 tegn og kun stå på én linje.");
        }

        if (string.IsNullOrWhiteSpace(request.UserName) || request.UserName.Trim().Length > 254 || request.UserName.Any(char.IsControl))
        {
            return Invalid(nameof(request.UserName), "Skriv brugernavnet til postkassen (hos de fleste udbydere hele mailadressen).");
        }

        var hasPassword = request.PasswordChange switch
        {
            SecretChange.Replace => !string.IsNullOrEmpty(request.NewPassword),
            SecretChange.Clear => false,
            _ => existing?.HasPassword == true
        };
        if (!hasPassword)
        {
            return Invalid(nameof(request.NewPassword), "Skriv adgangskoden til postkassen.");
        }

        if (request.NewPassword is { Length: > 500 })
        {
            return Invalid(nameof(request.NewPassword), "Adgangskoden må højst være 500 tegn.");
        }

        if (!IsHost(request.ImapHost))
        {
            return Invalid(nameof(request.ImapHost), "Skriv IMAP-serverens navn uden http:// og port, fx imap.example.dk.");
        }

        if (request.ImapPort is < 1 or > 65535)
        {
            return Invalid(nameof(request.ImapPort), "Porten skal være mellem 1 og 65535.");
        }

        if (!IsHost(request.SmtpHost))
        {
            return Invalid(nameof(request.SmtpHost), "Skriv SMTP-serverens navn uden http:// og port, fx smtp.example.dk.");
        }

        if (request.SmtpPort is < 1 or > 65535)
        {
            return Invalid(nameof(request.SmtpPort), "Porten skal være mellem 1 og 65535.");
        }

        if (request.TimeoutSeconds is < 5 or > 300)
        {
            return Invalid(nameof(request.TimeoutSeconds), "Timeout skal være mellem 5 og 300 sekunder.");
        }

        if (request.InitialSyncDays is < 1 or > 365)
        {
            return Invalid(nameof(request.InitialSyncDays), "Antal dage skal være mellem 1 og 365.");
        }

        var names = request.Folders.Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
        if (names.Count > MaxFolders)
        {
            return Invalid(nameof(request.Folders), $"Højst {MaxFolders} mapper.");
        }

        if (names.Any(x => x.Length > 500 || x.Any(char.IsControl)))
        {
            return Invalid(nameof(request.Folders), "Et mappenavn må højst være 500 tegn og kun stå på én linje.");
        }

        return null;
    }

    /// <summary>Et værtsnavn eller en IP-adresse uden skema, port, sti og mellemrum.</summary>
    private static bool IsHost(string? host)
    {
        var value = host?.Trim();
        return !string.IsNullOrEmpty(value) && value.Length <= 253 && HostPattern().IsMatch(value) &&
               Uri.CheckHostName(value) is UriHostNameType.Dns or UriHostNameType.IPv4 or UriHostNameType.IPv6;
    }

    [GeneratedRegex(@"^[A-Za-z0-9.\-:\[\]]+$")]
    private static partial Regex HostPattern();
}
