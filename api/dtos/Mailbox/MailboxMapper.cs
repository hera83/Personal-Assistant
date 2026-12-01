using api.Data.Models;
using api.Infrastructure.Connections;
using api.Managers.Connections.Dtos;
using api.Managers.Mail.Dtos;
using api.Repositories.Mailboxes.Dtos;

namespace api.Dtos.Mailbox;

public static class MailboxMapper
{
    public static GetMailboxResponseDto ToGetMailboxResponseDto(this MailboxDto? mailbox) =>
        new() { Mailbox = mailbox is null ? null : Fill(new MailboxItemDto(), mailbox) };

    public static SaveMailboxResponseDto ToSaveMailboxResponseDto(this MailboxDto mailbox) => Fill(new SaveMailboxResponseDto(), mailbox);

    public static MailboxSettingsDto ToMailboxSettingsDto(this SaveMailboxRequestDto request) => new()
    {
        Address = request.Address,
        SenderName = request.SenderName ?? string.Empty,
        UserName = request.UserName,
        PasswordChange = Enum.Parse<SecretChange>(request.PasswordChange),
        NewPassword = request.NewPassword,
        ImapHost = request.ImapHost,
        ImapPort = request.ImapPort,
        ImapSecurity = Enum.Parse<MailSecurity>(request.ImapSecurity),
        SmtpHost = request.SmtpHost,
        SmtpPort = request.SmtpPort,
        SmtpSecurity = Enum.Parse<MailSecurity>(request.SmtpSecurity),
        TimeoutSeconds = request.TimeoutSeconds,
        InitialSyncDays = request.InitialSyncDays,
        OwnerUserId = request.OwnerUserId,
        IsSystemSender = request.IsSystemSender,
        IsActive = request.IsActive,
        Folders = request.Folders ?? []
    };

    public static TestMailboxResponseDto ToTestMailboxResponseDto(this MailboxTestResultDto result) => new()
    {
        ImapOk = result.ImapOk,
        ImapMessage = result.ImapMessage,
        SmtpOk = result.SmtpOk,
        SmtpMessage = result.SmtpMessage,
        Folders = result.Folders,
        TrashFolder = result.TrashFolder,
        SentFolder = result.SentFolder,
        SupportsIdle = result.SupportsIdle,
        CheckedAt = result.CheckedAt
    };

    private static T Fill<T>(T dto, MailboxDto mailbox) where T : MailboxItemDto
    {
        dto.Id = mailbox.Id;
        dto.Address = mailbox.Address;
        dto.SenderName = mailbox.SenderName;
        dto.UserName = mailbox.UserName;
        dto.HasPassword = mailbox.HasPassword;
        dto.ImapHost = mailbox.ImapHost;
        dto.ImapPort = mailbox.ImapPort;
        dto.ImapSecurity = mailbox.ImapSecurity.ToString();
        dto.SmtpHost = mailbox.SmtpHost;
        dto.SmtpPort = mailbox.SmtpPort;
        dto.SmtpSecurity = mailbox.SmtpSecurity.ToString();
        dto.TimeoutSeconds = mailbox.TimeoutSeconds;
        dto.InitialSyncDays = mailbox.InitialSyncDays;
        dto.OwnerUserId = mailbox.OwnerUserId;
        dto.IsSystemSender = mailbox.IsSystemSender;
        dto.IsActive = mailbox.IsActive;
        dto.ImapStatus = mailbox.ImapStatus.ToString();
        dto.ImapStatusMessage = mailbox.ImapStatusMessage;
        dto.ImapCheckedAt = mailbox.ImapCheckedAt;
        dto.SmtpStatus = mailbox.SmtpStatus.ToString();
        dto.SmtpStatusMessage = mailbox.SmtpStatusMessage;
        dto.SmtpCheckedAt = mailbox.SmtpCheckedAt;
        dto.LastSyncedAt = mailbox.LastSyncedAt;
        dto.Folders = mailbox.Folders.Select(x => x.Name).ToList();
        dto.UpdatedAt = mailbox.UpdatedAt;
        return dto;
    }
}
