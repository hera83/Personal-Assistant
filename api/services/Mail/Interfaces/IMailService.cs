using api.Services.Mail.Dtos.Common;
using api.Services.Mail.Dtos.Imap;
using api.Services.Mail.Dtos.Smtp;

namespace api.Services.Mail.Interfaces;

/// <summary>
/// Postkassens IMAP- og SMTP-server (step 20, light pattern uden HTTP med MailKit). Forbindelsen gives med ved hvert kald (connections.md).
/// Fejl kastes som MailException efter services.md regel 15. Må ikke forveksles med MailKit.IMailService. Se Documents/Mail.md.
/// </summary>
public interface IMailService
{
    /// <summary>Forbinder og logger ind med IMAP. Sessionen bruges af overvågningen til at åbne mapper, hente mails og vente med IDLE.</summary>
    Task<IMailSession> OpenSessionAsync(MailConnectionDto connection, CancellationToken cancellationToken = default);

    /// <summary>Test forbindelse for IMAP: logger ind og henter mapperne.</summary>
    Task<ImapTestResultDto> TestImapAsync(MailConnectionDto connection, CancellationToken cancellationToken = default);

    /// <summary>Test forbindelse for SMTP: forbinder og logger ind uden at sende noget.</summary>
    Task TestSmtpAsync(MailConnectionDto connection, CancellationToken cancellationToken = default);

    /// <summary>Henter én vedhæftning fra en mail på serveren. 404, når mailen eller vedhæftningen ikke findes, og 400, når den er for stor.</summary>
    Task<MailAttachmentContentDto> GetAttachmentAsync(MailConnectionDto connection, string folder, long uidValidity, long uid, int ordinal, long maxBytes,
        CancellationToken cancellationToken = default);

    /// <summary>Flytter en mail til serverens papirkurv. false, når mailen ikke findes på serveren længere. 409, når der ingen papirkurv er.</summary>
    Task<bool> MoveToTrashAsync(MailConnectionDto connection, string folder, long uidValidity, long uid, CancellationToken cancellationToken = default);

    /// <summary>Sender en mail med SMTP og lægger evt. en kopi i Sendt med IMAP (OutgoingMailDto.SaveToSent).</summary>
    Task<SentMailDto> SendAsync(MailConnectionDto connection, OutgoingMailDto mail, CancellationToken cancellationToken = default);
}
