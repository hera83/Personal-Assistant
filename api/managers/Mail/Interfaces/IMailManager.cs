using api.Managers.Mail.Dtos;
using api.Repositories.Mailboxes.Dtos;
using api.Repositories.MailMessages.Dtos;

namespace api.Managers.Mail.Interfaces;

/// <summary>
/// Assistentens postkasse (step 20): opsætningen, overvågningen, mails for postkassens ejer og afsendelse fra ejerens postkasse eller fra
/// Systemets afsender. Se Documents/Mail.md.
/// </summary>
public interface IMailManager
{
    /// <summary>Postkassen set fra brugeren: ejer, kan sende, adresse, status og antal ulæste.</summary>
    Task<MailStatusDto> GetStatusAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Ejer brugeren den aktive postkasse? Bestemmer, om assistenten får mail-værktøjerne.</summary>
    Task<bool> HasMailboxAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<MailboxDto?> GetMailboxAsync(CancellationToken cancellationToken = default);

    /// <summary>Tjekker og gemmer postkassen. Skiftes ejeren, IMAP-serveren eller brugernavnet, slettes de hentede mails, og alt hentes forfra.</summary>
    Task<MailResultDto<MailboxDto>> SaveMailboxAsync(MailboxSettingsDto request, CancellationToken cancellationToken = default);

    /// <summary>Sletter postkassen og alle hentede mails i appen (ikke på serveren).</summary>
    Task<bool> DeleteMailboxAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// En runde i overvågningen: henter nye mails i alle mapper, fjerner dem, der er slettet på serveren, laver notifikationer og venter derefter
    /// med IDLE i højst idle på nye mails i den første mappe. En fejl fra serveren gemmes som status.
    /// </summary>
    Task<MailSyncResultDto> MonitorAsync(TimeSpan idle, CancellationToken cancellationToken = default);

    Task<MailResultDto<MailMessagePageDto>> GetPageAsync(Guid userId, int skip, int take, bool unreadOnly, DateTime? sinceUtc,
        CancellationToken cancellationToken = default);

    Task<MailResultDto<List<MailMessageListItemDto>>> SearchAsync(Guid userId, string query, int take, CancellationToken cancellationToken = default);

    Task<MailResultDto<MailMessageDto>> GetAsync(Guid userId, Guid mailId, CancellationToken cancellationToken = default);

    Task<MailResultDto<bool>> SetReadAsync(Guid userId, Guid mailId, bool isRead, CancellationToken cancellationToken = default);

    /// <summary>Flytter mailen til serverens papirkurv og fjerner den i appen.</summary>
    Task<MailResultDto<MailMessageDto>> DeleteAsync(Guid userId, Guid mailId, CancellationToken cancellationToken = default);

    Task<MailResultDto<MailAttachmentFileDto>> DownloadAttachmentAsync(Guid userId, Guid mailId, Guid attachmentId, CancellationToken cancellationToken = default);

    /// <summary>Gemmer en vedhæftning i Dokumenter, som standard i Dokumenthotel/Mail. Kun de typer, Dokumenter kan gemme.</summary>
    Task<MailResultDto<SavedAttachmentDto>> SaveAttachmentAsync(Guid userId, Guid mailId, Guid attachmentId, string? folderPath,
        CancellationToken cancellationToken = default);

    Task<MailResultDto<SentMailResultDto>> SendAsync(Guid userId, SendMailDto mail, CancellationToken cancellationToken = default);

    Task<MailResultDto<SentMailResultDto>> ReplyAsync(Guid userId, Guid mailId, ReplyMailDto reply, CancellationToken cancellationToken = default);

    /// <summary>Er der en aktiv Systemets afsender (Glemt adgangskode?)?</summary>
    Task<bool> IsSystemSenderAvailableAsync(CancellationToken cancellationToken = default);

    Task<MailResultDto<SentMailResultDto>> SendSystemAsync(SystemMailDto mail, CancellationToken cancellationToken = default);
}
