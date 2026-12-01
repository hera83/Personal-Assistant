using Microsoft.AspNetCore.Mvc.Rendering;
using web.Extensions;
using web.Managers.Mailbox.Dtos;
using web.Services.AssistantApi.Dtos.Mailbox;

namespace web.ViewModels.Mailbox;

public static class MailboxViewModelMapper
{
    private static readonly (string Value, string Text)[] Securities = [("SslOnConnect", "SSL/TLS"), ("StartTls", "STARTTLS")];

    public static IndexMailboxViewModel ToIndexMailboxViewModel(this MailboxSettingsDto settings, string? message, string? error, string? serverFolders)
    {
        var mailbox = settings.Mailbox;
        var model = mailbox is null
            ? new IndexMailboxViewModel()
            : new IndexMailboxViewModel
            {
                Address = mailbox.Address,
                SenderName = mailbox.SenderName,
                UserName = mailbox.UserName,
                ImapHost = mailbox.ImapHost,
                ImapPort = mailbox.ImapPort,
                ImapSecurity = mailbox.ImapSecurity,
                SmtpHost = mailbox.SmtpHost,
                SmtpPort = mailbox.SmtpPort,
                SmtpSecurity = mailbox.SmtpSecurity,
                Folders = string.Join(", ", mailbox.Folders),
                InitialSyncDays = mailbox.InitialSyncDays,
                TimeoutSeconds = mailbox.TimeoutSeconds,
                OwnerUserId = mailbox.OwnerUserId,
                IsSystemSender = mailbox.IsSystemSender,
                IsActive = mailbox.IsActive
            };
        model.Message = message;
        model.Error = error;
        model.ServerFolders = string.IsNullOrEmpty(serverFolders) ? [] : serverFolders.Split('\n').ToList();
        return model.WithOptions(settings);
    }

    /// <summary>Visningsfelterne og listerne. Fyldes igen, når en POST fejler (controllers.md regel 33).</summary>
    public static IndexMailboxViewModel WithOptions(this IndexMailboxViewModel model, MailboxSettingsDto settings)
    {
        var mailbox = settings.Mailbox;
        model.HasMailbox = mailbox is not null;
        model.HasPassword = mailbox?.HasPassword == true;
        model.Imap = Status(mailbox?.IsActive, mailbox?.ImapStatus, mailbox?.ImapStatusMessage, mailbox?.ImapCheckedAt);
        model.Smtp = Status(mailbox?.IsActive, mailbox?.SmtpStatus, mailbox?.SmtpStatusMessage, mailbox?.SmtpCheckedAt);
        model.LastSyncedText = mailbox?.LastSyncedAt?.ToLocalDisplay();
        model.Owners = [new SelectListItem("Ingen ejer (der hentes ingen mails)", string.Empty, model.OwnerUserId is null)];
        model.Owners.AddRange(settings.Users.OrderBy(x => x.DisplayName, StringComparer.Create(new System.Globalization.CultureInfo("da-DK"), true))
            .Select(x => new SelectListItem($"{x.DisplayName} ({x.UserName})", x.Id.ToString(), x.Id == model.OwnerUserId)));
        if (model.OwnerUserId is { } owner && settings.Users.All(x => x.Id != owner))
        {
            model.Owners.Add(new SelectListItem("En bruger, der ikke findes længere", owner.ToString(), true));
        }

        model.SecurityOptions = Securities.Select(x => new SelectListItem(x.Text, x.Value)).ToList();
        return model;
    }

    public static SaveMailboxRequestDto ToSaveMailboxRequestDto(this IndexMailboxViewModel model) => new()
    {
        Address = model.Address.Trim(),
        SenderName = model.SenderName?.Trim() ?? string.Empty,
        UserName = model.UserName.Trim(),
        PasswordChange = string.IsNullOrEmpty(model.NewPassword) ? "Keep" : "Replace",
        NewPassword = string.IsNullOrEmpty(model.NewPassword) ? null : model.NewPassword,
        ImapHost = model.ImapHost.Trim(),
        ImapPort = model.ImapPort,
        ImapSecurity = model.ImapSecurity,
        SmtpHost = model.SmtpHost.Trim(),
        SmtpPort = model.SmtpPort,
        SmtpSecurity = model.SmtpSecurity,
        TimeoutSeconds = model.TimeoutSeconds,
        InitialSyncDays = model.InitialSyncDays,
        OwnerUserId = model.OwnerUserId,
        IsSystemSender = model.IsSystemSender,
        IsActive = model.IsActive,
        Folders = model.Folders.Split([',', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()
    };

    private static MailboxStatusViewModel Status(bool? active, string? status, string? message, DateTime? checkedAt) => new()
    {
        Label = active == false ? "Slået fra" : status switch
        {
            "Ok" => "Svarer",
            "Error" => "Fejl",
            _ => "Ikke tjekket"
        },
        BadgeClass = active == false ? string.Empty : status switch
        {
            "Ok" => "badge-success",
            "Error" => "badge-danger",
            _ => string.Empty
        },
        Message = message,
        CheckedText = checkedAt?.ToLocalDisplay()
    };
}
