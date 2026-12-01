using api.Data;
using api.Data.Models;
using api.Infrastructure.Connections;
using api.Repositories.Mailboxes.Dtos;
using api.Repositories.Mailboxes.Interfaces;
using api.Repositories.Mailboxes.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.Mailboxes;

/// <summary>
/// Assistentens postkasse (step 20). Der er højst én række, som gemmes eller opdateres med SaveAsync. Adgangskoden krypteres med
/// ConnectionSecretProtector og forlader kun repositoriet dekrypteret i GetConnectionAsync (connections.md regel 2-4). Mapperne, der
/// overvåges, ejes af postkassen (repositories.md regel 4). Mails ligger i MailMessages og slettes af manageren først.
/// </summary>
public class MailboxRepository(ApiDbContext dbContext, ConnectionSecretProtector protector) : IMailboxRepository
{
    public Task<MailboxDto?> GetAsync(CancellationToken cancellationToken = default) =>
        dbContext.Mailboxes.AsNoTracking()
            .OrderBy(x => x.CreatedAt)
            .Select(MailboxMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<MailboxAccessDto?> GetAccessAsync(CancellationToken cancellationToken = default) =>
        dbContext.Mailboxes.AsNoTracking()
            .OrderBy(x => x.CreatedAt)
            .Select(MailboxMapper.ToAccessExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<SavedMailboxDto> SaveAsync(SaveMailboxDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Mailboxes.Include(x => x.Folders).OrderBy(x => x.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        var created = entity is null;
        if (entity is null)
        {
            entity = new Mailbox();
            dbContext.Mailboxes.Add(entity);
        }

        var newPassword = dto.PasswordChange switch
        {
            SecretChange.Replace when !string.IsNullOrEmpty(dto.NewPassword) => protector.Protect(dto.NewPassword),
            SecretChange.Clear => null,
            _ => entity.EncryptedPassword
        };
        var passwordChanged = dto.PasswordChange is SecretChange.Replace or SecretChange.Clear && newPassword != entity.EncryptedPassword;
        var syncReset = dto.ApplyTo(entity, passwordChanged) && !created;
        entity.EncryptedPassword = newPassword;

        // Mapperne: dem, der stadig overvåges, beholder hvor langt hentningen er nået, medmindre postkassen hentes forfra.
        var removed = entity.Folders.Where(x => !dto.Folders.Contains(x.Name, StringComparer.Ordinal)).ToList();
        foreach (var folder in removed)
        {
            entity.Folders.Remove(folder);
            dbContext.MailboxFolders.Remove(folder);
        }

        for (var i = 0; i < dto.Folders.Count; i++)
        {
            var folder = entity.Folders.FirstOrDefault(x => x.Name == dto.Folders[i]);
            if (folder is null)
            {
                folder = new MailboxFolder { MailboxId = entity.Id, Name = dto.Folders[i] };
                entity.Folders.Add(folder);
                dbContext.MailboxFolders.Add(folder);
            }
            else if (syncReset)
            {
                folder.UidValidity = 0;
                folder.LastUid = 0;
                folder.LastSyncedAt = null;
            }

            folder.SortOrder = i;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new SavedMailboxDto
        {
            Mailbox = entity.ToDto(),
            Created = created,
            SyncReset = syncReset,
            RemovedFolders = removed.Select(x => x.Name).ToList()
        };
    }

    public async Task<bool> DeleteAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Mailboxes.ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<MailboxConnectionDto?> GetConnectionAsync(CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Mailboxes.AsNoTracking().Include(x => x.Folders).OrderBy(x => x.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        return entity is null
            ? null
            : new MailboxConnectionDto
            {
                Id = entity.Id,
                Address = entity.Address,
                SenderName = entity.SenderName,
                UserName = entity.UserName,
                Password = entity.EncryptedPassword is null ? null : protector.Unprotect(entity.EncryptedPassword),
                ImapHost = entity.ImapHost,
                ImapPort = entity.ImapPort,
                ImapSecurity = entity.ImapSecurity,
                SmtpHost = entity.SmtpHost,
                SmtpPort = entity.SmtpPort,
                SmtpSecurity = entity.SmtpSecurity,
                TimeoutSeconds = entity.TimeoutSeconds,
                InitialSyncDays = entity.InitialSyncDays,
                OwnerUserId = entity.OwnerUserId,
                IsSystemSender = entity.IsSystemSender,
                IsActive = entity.IsActive,
                ImapStatus = entity.ImapStatus,
                SmtpStatus = entity.SmtpStatus,
                Folders = entity.Folders.OrderBy(x => x.SortOrder).Select(x => new MailboxFolderDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    UidValidity = x.UidValidity,
                    LastUid = x.LastUid,
                    LastSyncedAt = x.LastSyncedAt
                }).ToList()
            };
    }

    public async Task<bool> UpdateImapStatusAsync(ConnectionStatus status, string? message, bool synced, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Mailboxes.OrderBy(x => x.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        if (entity is null)
        {
            return false;
        }

        var now = DateTime.UtcNow;
        entity.ImapStatus = status;
        entity.ImapStatusMessage = Truncate(message);
        entity.ImapCheckedAt = now;
        if (synced)
        {
            entity.LastSyncedAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> UpdateSmtpStatusAsync(ConnectionStatus status, string? message, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Mailboxes.OrderBy(x => x.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        if (entity is null)
        {
            return false;
        }

        entity.SmtpStatus = status;
        entity.SmtpStatusMessage = Truncate(message);
        entity.SmtpCheckedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> UpdateFolderAsync(Guid folderId, long uidValidity, long lastUid, CancellationToken cancellationToken = default) =>
        await dbContext.MailboxFolders.Where(x => x.Id == folderId)
            .ExecuteUpdateAsync(x => x
                .SetProperty(f => f.UidValidity, uidValidity)
                .SetProperty(f => f.LastUid, lastUid)
                .SetProperty(f => f.LastSyncedAt, DateTime.UtcNow)
                .SetProperty(f => f.UpdatedAt, DateTime.UtcNow), cancellationToken) > 0;

    public Task<int> ResetFoldersAsync(CancellationToken cancellationToken = default) =>
        dbContext.MailboxFolders.ExecuteUpdateAsync(x => x
            .SetProperty(f => f.UidValidity, 0L)
            .SetProperty(f => f.LastUid, 0L)
            .SetProperty(f => f.LastSyncedAt, (DateTime?)null)
            .SetProperty(f => f.UpdatedAt, DateTime.UtcNow), cancellationToken);

    /// <summary>
    /// Ejeren er slettet: postkassen mister sin ejer og hentes forfra for en ny ejer, men er stadig Systemets afsender, til en administrator
    /// ændrer det (step 20, Beslutninger).
    /// </summary>
    public async Task<int> ClearOwnerAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var cleared = await dbContext.Mailboxes.Where(x => x.OwnerUserId == userId)
            .ExecuteUpdateAsync(x => x
                .SetProperty(m => m.OwnerUserId, (Guid?)null)
                .SetProperty(m => m.LastSyncedAt, (DateTime?)null)
                .SetProperty(m => m.UpdatedAt, DateTime.UtcNow), cancellationToken);
        if (cleared > 0)
        {
            await ResetFoldersAsync(cancellationToken);
        }

        return cleared;
    }

    private static string? Truncate(string? message) => message is { Length: > 2000 } ? message[..2000] : message;
}
