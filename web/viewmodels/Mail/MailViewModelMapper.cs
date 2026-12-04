using web.Extensions;
using web.Services.AssistantApi.Dtos.Deliverables;
using web.Services.AssistantApi.Dtos.Mail;
using web.Services.AssistantApi.Dtos.Meetings;

namespace web.ViewModels.Mail;

public static class MailViewModelMapper
{
    public static IndexMailViewModel ToIndexMailViewModel(this MailStatusDto status, MailListDto? list, string? query, int page, int pageSize, bool isAdmin,
        DateTime nowUtc, string? message, string? error) => new()
    {
        HasMailbox = status.HasMailbox,
        IsAdmin = isAdmin,
        Address = status.Address,
        StatusError = status.ImapStatus == "Error" ? status.ImapStatusMessage : null,
        LastSyncedText = status.LastSyncedAt?.ToLocalDisplay(),
        Query = query,
        Page = page,
        HasNext = list is not null && string.IsNullOrWhiteSpace(query) && page * pageSize < list.TotalCount,
        TotalCount = list?.TotalCount ?? 0,
        UnreadCount = status.UnreadCount,
        Items = list?.Items.Select(x => new MailRowViewModel
        {
            Id = x.Id,
            From = string.IsNullOrWhiteSpace(x.FromName) ? x.FromAddress : x.FromName,
            Subject = string.IsNullOrWhiteSpace(x.Subject) ? "(intet emne)" : x.Subject,
            Snippet = x.Snippet,
            TimeText = x.SentAt.ToMessageTimeDisplay(nowUtc),
            IsRead = x.IsRead,
            AttachmentCount = x.AttachmentCount
        }).ToList() ?? [],
        Message = message,
        Error = error
    };

    public static ReadMailViewModel ToReadMailViewModel(this MailDto mail, string? message, string? error) => new()
    {
        Id = mail.Id,
        Subject = string.IsNullOrWhiteSpace(mail.Subject) ? "(intet emne)" : mail.Subject,
        From = string.IsNullOrWhiteSpace(mail.FromName) ? mail.FromAddress : $"{mail.FromName} <{mail.FromAddress}>",
        ReplyTo = string.IsNullOrWhiteSpace(mail.ReplyToAddress) || string.Equals(mail.ReplyToAddress, mail.FromAddress, StringComparison.OrdinalIgnoreCase)
            ? null
            : mail.ReplyToAddress,
        To = string.Join(", ", mail.To),
        Cc = mail.Cc.Count == 0 ? null : string.Join(", ", mail.Cc),
        TimeText = mail.SentAt.ToLocalDisplay(),
        TextBody = mail.TextBody,
        HtmlBody = mail.HtmlBody,
        IsPartial = mail.IsPartial,
        Attachments = mail.Attachments.Select(x => new MailAttachmentViewModel
        {
            Id = x.Id,
            FileName = x.FileName,
            SizeText = x.SizeBytes.ToByteSizeDisplay(),
            CanSave = x.CanSaveToDocuments
        }).ToList(),
        Message = message,
        Error = error
    };

    /// <summary>Del et referat: mødets deltagere med e-mail er valgt på forhånd, og Referat.md er vedhæftet.</summary>
    public static ShareMailViewModel ToShareReportViewModel(this MeetingDto meeting, MailStatusDto status, string userName) => new()
    {
        MeetingId = meeting.Id,
        Heading = $"Del referatet af »{meeting.Title}«",
        AttachmentName = "Referat.md",
        CanSend = status.CanSend,
        FromText = FromText(status),
        BackUrl = $"/Meetings/Details/{meeting.Id}#referat",
        Recipients = Recipients(meeting),
        Subject = $"Referat: {meeting.Title}",
        Body = $"Hej\n\nHer er referatet fra mødet »{meeting.Title}«.\n\nVenlig hilsen\n{userName}"
    };

    /// <summary>Del en leverance: deltagerne fra mødet, den er lavet ud fra, og filen vedhæftet.</summary>
    public static ShareMailViewModel ToShareDeliverableViewModel(this DeliverableDto deliverable, MeetingDto? meeting, MailStatusDto status, string userName) => new()
    {
        DeliverableId = deliverable.Id,
        Heading = $"Del {Definite(deliverable.KindName)} »{deliverable.FileName}«",
        AttachmentName = deliverable.FileName,
        CanSend = status.CanSend,
        FromText = FromText(status),
        BackUrl = deliverable.MeetingId is { } meetingId ? $"/Meetings/Details/{meetingId}#leverancer" : "/Deliverables",
        Recipients = meeting is null ? [] : Recipients(meeting),
        Subject = $"{deliverable.KindName}: {Path.GetFileNameWithoutExtension(deliverable.FileName)}",
        Body = $"Hej\n\nHer er {Definite(deliverable.KindName)}{(meeting is null ? string.Empty : $" fra mødet »{meeting.Title}«")}.\n\nVenlig hilsen\n{userName}"
    };

    /// <summary>"Projektplan" bliver "projektplanen", og "POC-specifikation" bliver "POC-specifikationen".</summary>
    private static string Definite(string kindName) =>
        kindName.Length > 1 && char.IsUpper(kindName[0]) && char.IsLower(kindName[1]) ? char.ToLowerInvariant(kindName[0]) + kindName[1..] + "en" : kindName + "en";

    /// <summary>De valgte deltagere og de andre modtagere, som api får dem (api tjekker adresserne).</summary>
    public static SendMailRequestDto ToSendMailRequestDto(this ShareMailViewModel model, Guid documentFileId, string? replyTo) => new()
    {
        To = model.Recipients.Where(x => x.Selected && !string.IsNullOrWhiteSpace(x.Email))
            .Select(x => string.IsNullOrWhiteSpace(x.Name) ? x.Email.Trim() : $"{x.Name.Trim()} <{x.Email.Trim()}>")
            .Concat(string.IsNullOrWhiteSpace(model.OtherRecipients) ? [] : [model.OtherRecipients])
            .ToList(),
        Subject = model.Subject.Trim(),
        Body = model.Body ?? string.Empty,
        DocumentFileIds = [documentFileId],
        ReplyTo = replyTo
    };

    /// <summary>
    /// Beskeden efter Gem i Dokumenter (step 54): en vedhæftning, der ikke er Markdown, laves til Markdown, og beskeden siger det og det, der
    /// ikke kom med.
    /// </summary>
    public static string SavedMessage(this SavedMailAttachmentDto saved)
    {
        var message = saved.ConvertedFrom is null
            ? $"Vedhæftningen er gemt som {saved.Path}."
            : $"Vedhæftningen er lavet til Markdown og gemt som {saved.Path}.";
        return saved.Warnings.Count == 0
            ? message
            : $"{message} {string.Join(" ", saved.Warnings.Select(x => x.Trim().TrimEnd('.') + "."))}";
    }

    private static List<ShareRecipientViewModel> Recipients(MeetingDto meeting) =>
        meeting.Participants.Where(x => !string.IsNullOrWhiteSpace(x.Email))
            .Select(x => new ShareRecipientViewModel { Name = x.Name, Email = x.Email!, Selected = true })
            .ToList();

    private static string FromText(MailStatusDto status) =>
        status.HasMailbox
            ? $"Sendes fra assistentens postkasse ({status.Address}), og en kopi lægges i Sendt."
            : "Sendes fra systemets afsender. Svar går til din egen e-mail, hvis den står på din bruger.";
}
