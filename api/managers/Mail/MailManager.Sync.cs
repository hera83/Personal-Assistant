using api.Data.Models;
using api.Infrastructure.Connections;
using api.Managers.Mail.Dtos;
using api.Managers.Notifications;
using api.Repositories.Mailboxes.Dtos;
using api.Repositories.MailMessages.Dtos;
using api.Services.Mail;
using api.Services.Mail.Dtos.Imap;
using api.Services.Mail.Interfaces;

namespace api.Managers.Mail;

/// <summary>
/// Overvågningen af postkassen (step 20). En runde forbinder, henter nye mails i alle mapper og fjerner dem, der er slettet på serveren, og venter
/// derefter med IDLE på den første mappe, til runden er slut. Første gang en mappe hentes (eller når serveren har skiftet UIDVALIDITY), hentes kun
/// mails fra postkassens antal dage tilbage, og de giver ingen notifikationer. Mails behandles aldrig af sprogmodellen her (step 20, Beslutninger).
/// </summary>
public partial class MailManager
{
    /// <summary>Så mange mails hentes ad gangen fra serveren.</summary>
    private const int FetchBatchSize = 25;

    /// <summary>Flere nye mails på én gang giver én samlet notifikation.</summary>
    private const int MaxSingleNotifications = 3;

    public async Task<MailSyncResultDto> MonitorAsync(TimeSpan idle, CancellationToken cancellationToken = default)
    {
        var connection = await mailboxes.GetConnectionAsync(cancellationToken);
        if (connection is not { IsActive: true, OwnerUserId: not null } || connection.Folders.Count == 0)
        {
            return new MailSyncResultDto { Skipped = true };
        }

        var result = new MailSyncResultDto();
        var deadline = time.GetUtcNow() + idle;

        // Bevidst undtagelse fra services.md regel 14 (api/.claude/CLAUDE.md): overvågningen er et statusjob for postkassen, så en server,
        // der ikke svarer, gemmes som status, og næste runde prøver igen. Alle andre kald lader fejlen gå til GlobalExceptionHandler.
        try
        {
            await using var session = await mail.OpenSessionAsync(ToConnection(connection), cancellationToken);
            var states = connection.Folders.ToDictionary(x => x.Id);
            foreach (var folder in connection.Folders)
            {
                if (!await StillOwnedAsync(connection, cancellationToken))
                {
                    return result;
                }

                states[folder.Id] = await SyncFolderAsync(session, connection, states[folder.Id], result, cancellationToken);
            }

            await mailboxes.UpdateImapStatusAsync(ConnectionStatus.Ok, SyncMessage(session, connection.Folders.Count), synced: true, cancellationToken);

            // IDLE på den første mappe (normalt indbakken), til runden er slut. Uden IDLE hentes nye mails i næste runde.
            var first = connection.Folders[0];
            while (session.SupportsIdle && deadline - time.GetUtcNow() > TimeSpan.FromSeconds(1))
            {
                if (!await session.WaitForChangesAsync(deadline - time.GetUtcNow(), cancellationToken) || !await StillOwnedAsync(connection, cancellationToken))
                {
                    break;
                }

                states[first.Id] = await SyncFolderAsync(session, connection, states[first.Id], result, cancellationToken);
            }
        }
        catch (MailException ex)
        {
            logger.LogWarning("Mailbox sync failed with {StatusCode}: {Message}", (int)ex.StatusCode, ex.Message);
            await mailboxes.UpdateImapStatusAsync(ConnectionStatus.Error, ex.Message, synced: false, CancellationToken.None);
            result.Error = ex.Message;
        }
        catch (ConnectionSecretException ex)
        {
            logger.LogWarning("Mailbox sync failed: {Message}", ex.Message);
            await mailboxes.UpdateImapStatusAsync(ConnectionStatus.Error, ex.Message, synced: false, CancellationToken.None);
            result.Error = ex.Message;
        }

        return result;
    }

    /// <summary>Henter nye mails i mappen og fjerner dem, der er slettet på serveren. Returnerer mappens nye stade.</summary>
    private async Task<MailboxFolderDto> SyncFolderAsync(IMailSession session, MailboxConnectionDto connection, MailboxFolderDto folder,
        MailSyncResultDto result, CancellationToken cancellationToken)
    {
        var owner = connection.OwnerUserId!.Value;
        var info = await session.OpenFolderAsync(folder.Name, cancellationToken);
        var initial = folder.UidValidity == 0 || folder.UidValidity != info.UidValidity;
        if (folder.UidValidity != 0 && folder.UidValidity != info.UidValidity)
        {
            // Serveren har nummereret mappen forfra (RFC 3501 UIDVALIDITY): de gamle UID'er passer ikke længere.
            result.Removed += await messages.DeleteFolderAsync(connection.Id, folder.Name, cancellationToken);
        }

        var uids = initial
            ? await session.SearchSinceAsync(time.GetUtcNow().UtcDateTime.AddDays(-connection.InitialSyncDays), cancellationToken)
            : await session.SearchAfterAsync(folder.LastUid, cancellationToken);
        var lastUid = initial ? 0 : folder.LastUid;
        var added = new List<MailMessageListItemDto>();
        foreach (var batch in uids.Chunk(FetchBatchSize))
        {
            foreach (var fetched in await session.FetchAsync(batch, cancellationToken))
            {
                var stored = await messages.AddAsync(ToCreate(fetched, owner, connection.Id, folder.Name, info.UidValidity), cancellationToken);
                if (stored is not null)
                {
                    result.Added++;
                    if (!initial && !fetched.IsSeen)
                    {
                        added.Add(stored);
                    }
                }

                lastUid = Math.Max(lastUid, fetched.Uid);
            }

            // Hentningen gemmes efter hver portion, undtagen første gang, så en afbrudt første hentning ikke giver notifikationer bagefter.
            if (!initial)
            {
                await mailboxes.UpdateFolderAsync(folder.Id, info.UidValidity, lastUid, cancellationToken);
            }
        }

        // Første gang regnes alt til og med UIDNEXT - 1 som hentet, også ældre mails, der ikke kom med, så de aldrig ses som nye.
        if (initial)
        {
            var highest = info.UidNext > 0 ? info.UidNext - 1 : (await session.GetAllUidsAsync(cancellationToken)).DefaultIfEmpty(0).Max();
            lastUid = Math.Max(lastUid, highest);
        }

        await mailboxes.UpdateFolderAsync(folder.Id, info.UidValidity, lastUid, cancellationToken);
        result.Removed += await RemoveDeletedAsync(session, connection.Id, folder.Name, info.UidValidity, cancellationToken);
        result.Notified += await NotifyAsync(owner, added, cancellationToken);
        return new MailboxFolderDto
        {
            Id = folder.Id,
            Name = folder.Name,
            UidValidity = info.UidValidity,
            LastUid = lastUid,
            LastSyncedAt = time.GetUtcNow().UtcDateTime
        };
    }

    /// <summary>Mails, der er slettet på serveren (eller flyttet til en anden mappe), forsvinder også i appen.</summary>
    private async Task<int> RemoveDeletedAsync(IMailSession session, Guid mailboxId, string folder, long uidValidity, CancellationToken cancellationToken)
    {
        var stored = await messages.GetUidsAsync(mailboxId, folder, uidValidity, cancellationToken);
        if (stored.Count == 0)
        {
            return 0;
        }

        var onServer = (await session.GetAllUidsAsync(cancellationToken)).ToHashSet();
        var gone = stored.Where(x => !onServer.Contains(x.Uid)).Select(x => x.Id).ToList();
        return gone.Count == 0 ? 0 : await messages.DeleteByIdsAsync(mailboxId, gone, cancellationToken);
    }

    /// <summary>"Ny mail fra …: emne" for hver ny mail, eller én samlet notifikation, når der kommer mange på én gang.</summary>
    private async Task<int> NotifyAsync(Guid owner, List<MailMessageListItemDto> added, CancellationToken cancellationToken)
    {
        if (added.Count == 0)
        {
            return 0;
        }

        if (added.Count > MaxSingleNotifications)
        {
            await notifications.CreateAsync(NotificationTexts.NewMails(owner, added.Count, time.GetUtcNow().UtcDateTime), cancellationToken);
            return 1;
        }

        foreach (var mail in added)
        {
            await notifications.CreateAsync(NotificationTexts.NewMail(owner, mail.Id, MailAddresses.Display(mail.FromName, mail.FromAddress), mail.Subject),
                cancellationToken);
        }

        return added.Count;
    }

    /// <summary>Er postkassen stadig aktiv med samme ejer? En administrator kan have ændret den, mens runden ventede.</summary>
    private async Task<bool> StillOwnedAsync(MailboxConnectionDto connection, CancellationToken cancellationToken)
    {
        var access = await mailboxes.GetAccessAsync(cancellationToken);
        return access is { IsActive: true } && access.Id == connection.Id && access.OwnerUserId == connection.OwnerUserId;
    }

    private static string SyncMessage(IMailSession session, int folders) =>
        (folders == 1 ? "Postkassen svarer, og 1 mappe er hentet." : $"Postkassen svarer, og {folders} mapper er hentet.") +
        (session.SupportsIdle ? " Nye mails kommer med det samme (IDLE)." : " Serveren kan ikke IDLE, så nye mails hentes ved hver runde.");

    private static CreateMailMessageDto ToCreate(FetchedMailDto fetched, Guid owner, Guid mailboxId, string folder, long uidValidity) => new()
    {
        UserId = owner,
        MailboxId = mailboxId,
        Folder = folder,
        UidValidity = uidValidity,
        Uid = fetched.Uid,
        InternetMessageId = fetched.MessageId,
        ReferencesHeader = fetched.References,
        FromName = fetched.FromName,
        FromAddress = fetched.FromAddress,
        ReplyToAddress = fetched.ReplyToAddress,
        To = fetched.To,
        Cc = fetched.Cc,
        Subject = fetched.Subject,
        SentAt = fetched.SentAtUtc,
        TextBody = fetched.TextBody,
        HtmlBody = fetched.HtmlBody,
        IsRead = fetched.IsSeen,
        SizeBytes = fetched.SizeBytes,
        IsPartial = fetched.IsPartial,
        Attachments = fetched.Attachments.Select(x => new CreateMailAttachmentDto
        {
            Ordinal = x.Ordinal,
            FileName = x.FileName,
            ContentType = x.ContentType,
            SizeBytes = x.SizeBytes
        }).ToList()
    };
}
