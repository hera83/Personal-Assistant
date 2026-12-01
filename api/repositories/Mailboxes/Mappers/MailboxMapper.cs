using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.Mailboxes.Dtos;

namespace api.Repositories.Mailboxes.Mappers;

public static class MailboxMapper
{
    public static readonly Expression<Func<Mailbox, MailboxDto>> ToDtoExpression = x => new MailboxDto
    {
        Id = x.Id,
        Address = x.Address,
        SenderName = x.SenderName,
        UserName = x.UserName,
        HasPassword = x.EncryptedPassword != null,
        ImapHost = x.ImapHost,
        ImapPort = x.ImapPort,
        ImapSecurity = x.ImapSecurity,
        SmtpHost = x.SmtpHost,
        SmtpPort = x.SmtpPort,
        SmtpSecurity = x.SmtpSecurity,
        TimeoutSeconds = x.TimeoutSeconds,
        InitialSyncDays = x.InitialSyncDays,
        OwnerUserId = x.OwnerUserId,
        IsSystemSender = x.IsSystemSender,
        IsActive = x.IsActive,
        ImapStatus = x.ImapStatus,
        ImapStatusMessage = x.ImapStatusMessage,
        ImapCheckedAt = x.ImapCheckedAt,
        SmtpStatus = x.SmtpStatus,
        SmtpStatusMessage = x.SmtpStatusMessage,
        SmtpCheckedAt = x.SmtpCheckedAt,
        LastSyncedAt = x.LastSyncedAt,
        Folders = x.Folders.OrderBy(f => f.SortOrder).Select(f => new MailboxFolderDto
        {
            Id = f.Id,
            Name = f.Name,
            UidValidity = f.UidValidity,
            LastUid = f.LastUid,
            LastSyncedAt = f.LastSyncedAt
        }).ToList(),
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<Mailbox, MailboxDto> CompiledToDto = ToDtoExpression.Compile();

    public static MailboxDto ToDto(this Mailbox entity) => CompiledToDto(entity);

    public static readonly Expression<Func<Mailbox, MailboxAccessDto>> ToAccessExpression = x => new MailboxAccessDto
    {
        Id = x.Id,
        Address = x.Address,
        OwnerUserId = x.OwnerUserId,
        IsSystemSender = x.IsSystemSender,
        IsActive = x.IsActive
    };

    /// <summary>
    /// Alt undtagen adgangskoden og mapperne, som repositoriet håndterer. Skifter IMAP- eller SMTP-forbindelsen, glemmes dens seneste status.
    /// Returnerer, om postkassen skal hentes forfra (ejeren, IMAP-serveren eller brugernavnet er skiftet).
    /// </summary>
    public static bool ApplyTo(this SaveMailboxDto dto, Mailbox entity, bool passwordChanged)
    {
        var imapChanged = passwordChanged || !Same(entity.ImapHost, dto.ImapHost) || entity.ImapPort != dto.ImapPort ||
                          entity.ImapSecurity != dto.ImapSecurity || !Same(entity.UserName, dto.UserName);
        var smtpChanged = passwordChanged || !Same(entity.SmtpHost, dto.SmtpHost) || entity.SmtpPort != dto.SmtpPort ||
                          entity.SmtpSecurity != dto.SmtpSecurity || !Same(entity.UserName, dto.UserName);
        var syncReset = entity.OwnerUserId != dto.OwnerUserId || !Same(entity.ImapHost, dto.ImapHost) || !Same(entity.UserName, dto.UserName);
        if (imapChanged)
        {
            entity.ImapStatus = ConnectionStatus.Unknown;
            entity.ImapStatusMessage = null;
            entity.ImapCheckedAt = null;
        }

        if (smtpChanged)
        {
            entity.SmtpStatus = ConnectionStatus.Unknown;
            entity.SmtpStatusMessage = null;
            entity.SmtpCheckedAt = null;
        }

        if (syncReset)
        {
            entity.LastSyncedAt = null;
        }

        entity.Address = dto.Address;
        entity.SenderName = dto.SenderName;
        entity.UserName = dto.UserName;
        entity.ImapHost = dto.ImapHost;
        entity.ImapPort = dto.ImapPort;
        entity.ImapSecurity = dto.ImapSecurity;
        entity.SmtpHost = dto.SmtpHost;
        entity.SmtpPort = dto.SmtpPort;
        entity.SmtpSecurity = dto.SmtpSecurity;
        entity.TimeoutSeconds = dto.TimeoutSeconds;
        entity.InitialSyncDays = dto.InitialSyncDays;
        entity.OwnerUserId = dto.OwnerUserId;
        entity.IsSystemSender = dto.IsSystemSender;
        entity.IsActive = dto.IsActive;
        return syncReset;
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
