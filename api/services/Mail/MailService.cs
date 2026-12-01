using System.Net;
using api.Services.Mail.Dtos.Common;
using api.Services.Mail.Dtos.Imap;
using api.Services.Mail.Dtos.Smtp;
using api.Services.Mail.Interfaces;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Search;
using MailKit.Security;
using MimeKit;
using MimeKit.Utils;

namespace api.Services.Mail;

/// <summary>
/// Postkassens IMAP- og SMTP-server med MailKit (step 20, light pattern uden HTTP). Forbindelsen gives med ved hvert kald, og hvert kald åbner
/// sin egen forbindelse (overvågningen holder sin åben i en runde med en session). Kun SSL/TLS og STARTTLS. Connect har sin egen korte
/// timeout (connections.md regel 11), og resten bruger postkassens Timeout. Grænsen for mails, der hentes helt, er Mail:MaxMessageBytes.
/// Må ikke forveksles med MailKit.MailService.
/// </summary>
public class MailService(IConfiguration configuration, MailTlsOptions tls, ILogger<MailService> logger) : Interfaces.IMailService
{
    public const long DefaultMaxMessageBytes = 30L * 1024 * 1024;
    /// <summary>Forbindelse, TLS og serverens hilsen (connections.md regel 11). Timeoutet fra Indstillinger gælder resten af kaldet.</summary>
    public static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(5);

    public async Task<IMailSession> OpenSessionAsync(MailConnectionDto connection, CancellationToken cancellationToken = default)
    {
        var client = await ConnectImapAsync(connection, cancellationToken);
        return new MailSession(client, connection, MaxMessageBytes);
    }

    public Task<ImapTestResultDto> TestImapAsync(MailConnectionDto connection, CancellationToken cancellationToken = default) =>
        WithImapAsync(connection, async client =>
        {
            var folders = await MailFolders.GetAllAsync(client, cancellationToken);
            return new ImapTestResultDto
            {
                Folders = folders.Select(x => x.FullName).ToList(),
                SupportsIdle = client.Capabilities.Contains(ImapCapability.Idle),
                TrashFolder = MailFolders.Trash(folders)?.FullName,
                SentFolder = MailFolders.Sent(folders)?.FullName
            };
        }, cancellationToken);

    public Task TestSmtpAsync(MailConnectionDto connection, CancellationToken cancellationToken = default) =>
        WithSmtpAsync(connection, _ => Task.FromResult(true), cancellationToken);

    public Task<MailAttachmentContentDto> GetAttachmentAsync(MailConnectionDto connection, string folder, long uidValidity, long uid, int ordinal,
        long maxBytes, CancellationToken cancellationToken = default) =>
        WithImapAsync(connection, async client =>
        {
            var source = await OpenAsync(client, folder, FolderAccess.ReadOnly, cancellationToken);
            if (source.UidValidity != uidValidity)
            {
                throw new MailException(HttpStatusCode.NotFound, "Mailen findes ikke længere på serveren.");
            }

            using var message = await source.GetMessageAsync(new UniqueId((uint)uid), cancellationToken);
            var entity = message.Attachments.ElementAtOrDefault(ordinal)
                         ?? throw new MailException(HttpStatusCode.NotFound, "Vedhæftningen findes ikke i mailen.");
            var content = new MemoryStream();
            try
            {
                MailParser.WriteContent(entity, content);
                if (content.Length > maxBytes)
                {
                    throw new MailException(HttpStatusCode.BadRequest, $"Vedhæftningen er for stor: højst {maxBytes / 1024 / 1024} MB.");
                }

                content.Position = 0;
                return new MailAttachmentContentDto
                {
                    FileName = MailParser.AttachmentName(entity, ordinal),
                    ContentType = entity.ContentType.MimeType,
                    Content = content
                };
            }
            catch
            {
                await content.DisposeAsync();
                throw;
            }
        }, cancellationToken);

    public Task<bool> MoveToTrashAsync(MailConnectionDto connection, string folder, long uidValidity, long uid, CancellationToken cancellationToken = default) =>
        WithImapAsync(connection, async client =>
        {
            var folders = await MailFolders.GetAllAsync(client, cancellationToken);
            var trash = MailFolders.Trash(folders)
                        ?? throw new MailException(HttpStatusCode.Conflict, "Postkassen har ingen papirkurv på serveren, som mailen kan flyttes til.");
            var source = await OpenAsync(client, folder, FolderAccess.ReadWrite, cancellationToken);
            var id = new UniqueId((uint)uid);
            if (source.UidValidity != uidValidity || (await source.SearchAsync(SearchQuery.Uids([id]), cancellationToken)).Count == 0)
            {
                return false;
            }

            if (source.FullName.Equals(trash.FullName, StringComparison.Ordinal))
            {
                // Allerede i papirkurven: slettes helt, som i et mailprogram. Kun denne mail, så UID EXPUNGE kræves (UIDPLUS).
                await source.StoreAsync(id, new StoreFlagsRequest(StoreAction.Add, MessageFlags.Deleted) { Silent = true }, cancellationToken);
                if (client.Capabilities.Contains(ImapCapability.UidPlus))
                {
                    await source.ExpungeAsync([id], cancellationToken);
                }

                return true;
            }

            await source.MoveToAsync(id, trash, cancellationToken);
            return true;
        }, cancellationToken);

    public async Task<SentMailDto> SendAsync(MailConnectionDto connection, OutgoingMailDto mail, CancellationToken cancellationToken = default)
    {
        using var message = Compose(connection, mail);
        await WithSmtpAsync(connection, async client =>
        {
            await client.SendAsync(message, cancellationToken);
            return true;
        }, cancellationToken);

        var sent = new SentMailDto { MessageId = message.MessageId ?? string.Empty };
        if (!mail.SaveToSent)
        {
            return sent;
        }

        // Bevidst undtagelse (api/.claude/CLAUDE.md): mailen er sendt, så en fejl i kopien til Sendt må ikke se ud, som om den ikke blev sendt.
        try
        {
            sent.SavedToSent = await WithImapAsync(connection, async client =>
            {
                var folders = await MailFolders.GetAllAsync(client, cancellationToken);
                var sentFolder = MailFolders.Sent(folders);
                if (sentFolder is null)
                {
                    return false;
                }

                await sentFolder.AppendAsync(new AppendRequest(message, MessageFlags.Seen), cancellationToken);
                return true;
            }, cancellationToken);
            sent.SentFolderNote = sent.SavedToSent ? null : "Postkassen har ingen Sendt-mappe på serveren, så der er ingen kopi.";
        }
        catch (MailException ex)
        {
            logger.LogWarning("The mail was sent, but the copy for the Sent folder failed with {StatusCode}", (int)ex.StatusCode);
            sent.SentFolderNote = $"Mailen er sendt, men kopien til Sendt fejlede: {ex.Message}";
        }

        return sent;
    }

    /// <summary>Mailen med afsender, modtagere, tråd og vedhæftninger. Message-ID har postkassens domæne.</summary>
    public static MimeMessage Compose(MailConnectionDto connection, OutgoingMailDto mail)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(connection.SenderName, connection.Address));
        foreach (var to in mail.To)
        {
            message.To.Add(MailboxAddress.Parse(to));
        }

        foreach (var cc in mail.Cc)
        {
            message.Cc.Add(MailboxAddress.Parse(cc));
        }

        if (!string.IsNullOrWhiteSpace(mail.ReplyTo))
        {
            message.ReplyTo.Add(MailboxAddress.Parse(mail.ReplyTo));
        }

        message.Subject = mail.Subject;
        message.Date = DateTimeOffset.UtcNow;
        var at = connection.Address.LastIndexOf('@');
        var domain = at > 0 ? connection.Address[(at + 1)..] : "localhost";
        message.MessageId = mail.Id == Guid.Empty ? MimeUtils.GenerateMessageId(domain) : $"{mail.Id:N}@{domain}";
        if (!string.IsNullOrWhiteSpace(mail.InReplyTo))
        {
            message.InReplyTo = mail.InReplyTo;
        }

        foreach (var reference in mail.References.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            message.References.Add(reference);
        }

        var body = new BodyBuilder { TextBody = mail.Body };
        foreach (var attachment in mail.Attachments)
        {
            body.Attachments.Add(attachment.FileName, attachment.Content, ContentType.Parse(attachment.ContentType));
        }

        message.Body = body.ToMessageBody();
        return message;
    }

    private long MaxMessageBytes =>
        long.TryParse(configuration["Mail:MaxMessageBytes"], out var value) && value >= 100_000 ? value : DefaultMaxMessageBytes;

    private async Task<T> WithImapAsync<T>(MailConnectionDto connection, Func<ImapClient, Task<T>> action, CancellationToken cancellationToken)
    {
        await using var session = (MailSession)await OpenSessionAsync(connection, cancellationToken);
        return await MailErrors.RunAsync("IMAP", connection.Imap, connection.TimeoutSeconds, () => action(session.Client), cancellationToken);
    }

    private Task<T> WithSmtpAsync<T>(MailConnectionDto connection, Func<SmtpClient, Task<T>> action, CancellationToken cancellationToken) =>
        MailErrors.RunAsync("SMTP", connection.Smtp, connection.TimeoutSeconds, async () =>
        {
            Validate(connection, connection.Smtp, "SMTP");
            using var client = new SmtpClient { Timeout = connection.TimeoutSeconds * 1000 };
            tls.Apply(client);
            await ConnectAsync(client, "SMTP", connection.Smtp, cancellationToken);
            await client.AuthenticateAsync(connection.UserName, connection.Password ?? string.Empty, cancellationToken);
            var result = await action(client);
            await client.DisconnectAsync(quit: true, cancellationToken);
            return result;
        }, cancellationToken);

    private Task<ImapClient> ConnectImapAsync(MailConnectionDto connection, CancellationToken cancellationToken) =>
        MailErrors.RunAsync("IMAP", connection.Imap, connection.TimeoutSeconds, async () =>
        {
            Validate(connection, connection.Imap, "IMAP");
            var client = new ImapClient { Timeout = connection.TimeoutSeconds * 1000 };
            try
            {
                tls.Apply(client);
                await ConnectAsync(client, "IMAP", connection.Imap, cancellationToken);
                await client.AuthenticateAsync(connection.UserName, connection.Password ?? string.Empty, cancellationToken);
                return client;
            }
            catch
            {
                client.Dispose();
                throw;
            }
        }, cancellationToken);

    /// <summary>Connect med sin egen korte timeout, så en adresse, der ikke svarer, opdages hurtigt (connections.md regel 11).</summary>
    private static async Task ConnectAsync(MailKit.MailService client, string protocol, MailServerDto server, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(ConnectTimeout);
        var options = server.Security == MailTransportSecurity.StartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.SslOnConnect;
        try
        {
            await client.ConnectAsync(server.Host, server.Port, options, timeout.Token);
        }
        catch (Exception) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            // Rammer timeoutet midt i TLS-forhandlingen, pakker MailKit annulleringen ind som SslHandshakeException. Det er stadig timeoutet.
            throw MailErrors.ConnectTimeout(protocol, server, ConnectTimeout);
        }
    }

    private static async Task<IMailFolder> OpenAsync(ImapClient client, string folder, FolderAccess access, CancellationToken cancellationToken)
    {
        var mailFolder = folder.Equals("INBOX", StringComparison.OrdinalIgnoreCase) ? client.Inbox : await client.GetFolderAsync(folder, cancellationToken);
        await mailFolder.OpenAsync(access, cancellationToken);
        return mailFolder;
    }

    /// <summary>Manglende indstillinger giver 500 med feltets navn, før der forbindes (services.md regel 15).</summary>
    private static void Validate(MailConnectionDto connection, MailServerDto server, string protocol)
    {
        if (string.IsNullOrWhiteSpace(server.Host))
        {
            throw new MailException(HttpStatusCode.InternalServerError, $"{protocol}-server er ikke sat under {MailErrors.SettingsPage}.");
        }

        if (server.Port is < 1 or > 65535)
        {
            throw new MailException(HttpStatusCode.InternalServerError, $"{protocol}-port er ikke sat under {MailErrors.SettingsPage}.");
        }

        if (string.IsNullOrWhiteSpace(connection.UserName))
        {
            throw new MailException(HttpStatusCode.InternalServerError, $"Brugernavn er ikke sat under {MailErrors.SettingsPage}.");
        }

        if (string.IsNullOrEmpty(connection.Password))
        {
            throw new MailException(HttpStatusCode.InternalServerError, $"Adgangskode er ikke sat under {MailErrors.SettingsPage}.");
        }
    }
}
