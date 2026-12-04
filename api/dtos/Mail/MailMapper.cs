using api.Extensions;
using api.Managers.Mail.Dtos;
using api.Repositories.MailMessages.Dtos;

namespace api.Dtos.Mail;

public static class MailMapper
{
    public static GetStatusMailResponseDto ToGetStatusMailResponseDto(this MailStatusDto status) => new()
    {
        HasMailbox = status.HasMailbox,
        CanSend = status.CanSend,
        SystemSenderAvailable = status.SystemSenderAvailable,
        Address = status.Address,
        ImapStatus = status.ImapStatus?.ToString(),
        ImapStatusMessage = status.ImapStatusMessage,
        LastSyncedAt = status.LastSyncedAt,
        UnreadCount = status.UnreadCount
    };

    public static GetAllMailResponseDto ToGetAllMailResponseDto(this MailMessagePageDto page) => new()
    {
        Items = page.Items.Select(ToListItem).ToList(),
        TotalCount = page.TotalCount,
        UnreadCount = page.UnreadCount
    };

    public static GetAllMailResponseDto ToGetAllMailResponseDto(this List<MailMessageListItemDto> hits) => new()
    {
        Items = hits.Select(ToListItem).ToList(),
        TotalCount = hits.Count
    };

    public static GetByIdMailResponseDto ToGetByIdMailResponseDto(this MailMessageDto message) => new()
    {
        Id = message.Id,
        FromName = message.FromName,
        FromAddress = message.FromAddress,
        ReplyToAddress = message.ReplyToAddress,
        To = message.To,
        Cc = message.Cc,
        Subject = message.Subject,
        SentAt = message.SentAt,
        TextBody = message.TextBody,
        HtmlBody = message.HtmlBody,
        IsRead = message.IsRead,
        SizeBytes = message.SizeBytes,
        IsPartial = message.IsPartial,
        Folder = message.Folder,
        Attachments = message.Attachments.Select(x => new MailAttachmentItemDto
        {
            Id = x.Id,
            FileName = x.FileName,
            ContentType = x.ContentType,
            SizeBytes = x.SizeBytes,
            // Alt, der kan laves om til Markdown (step 54): ikke billeder og gamle Office-formater, og højst 25 MB. Indholdet tjekkes, når den gemmes.
            CanSaveToDocuments = DocumentFileHelper.RejectionFor(x.FileName) is null && x.SizeBytes <= DocumentFileHelper.MaxUploadBytes
        }).ToList()
    };

    public static SaveAttachmentMailResponseDto ToSaveAttachmentMailResponseDto(this SavedAttachmentDto saved) => new()
    {
        FileId = saved.FileId,
        Path = saved.Path,
        ConvertedFrom = saved.ConvertedFrom,
        Warnings = saved.Warnings
    };

    public static SendMailDto ToSendMailDto(this SendMailRequestDto request) => new()
    {
        To = request.To,
        Cc = request.Cc ?? [],
        Subject = request.Subject,
        Body = request.Body ?? string.Empty,
        DocumentFileIds = request.DocumentFileIds ?? [],
        AllowSystemSender = true,
        ReplyTo = request.ReplyTo
    };

    public static SendMailResponseDto ToSendMailResponseDto(this SentMailResultDto sent) => new()
    {
        SentMailId = sent.SentMailId,
        From = sent.From,
        To = sent.To,
        Cc = sent.Cc,
        Subject = sent.Subject,
        Attachments = sent.Attachments,
        SavedToSent = sent.SavedToSent,
        Note = sent.Note
    };

    private static MailListItemDto ToListItem(MailMessageListItemDto x) => new()
    {
        Id = x.Id,
        FromName = x.FromName,
        FromAddress = x.FromAddress,
        Subject = x.Subject,
        SentAt = x.SentAt,
        Snippet = x.Snippet,
        IsRead = x.IsRead,
        AttachmentCount = x.AttachmentCount,
        IsPartial = x.IsPartial
    };
}
