using System.Linq.Expressions;
using api.Data.Models;
using api.Extensions;
using api.Repositories.MailMessages.Dtos;

namespace api.Repositories.MailMessages.Mappers;

public static class MailMessageMapper
{
    public const int SnippetChars = 200;

    public static readonly Expression<Func<MailMessage, MailMessageListItemDto>> ToListItemExpression = x => new MailMessageListItemDto
    {
        Id = x.Id,
        FromName = x.FromName,
        FromAddress = x.FromAddress,
        Subject = x.Subject,
        SentAt = x.SentAt,
        Snippet = x.Snippet,
        IsRead = x.IsRead,
        AttachmentCount = x.Attachments.Count,
        IsPartial = x.IsPartial
    };

    public static readonly Expression<Func<MailMessage, MailMessageDto>> ToDtoExpression = x => new MailMessageDto
    {
        Id = x.Id,
        UserId = x.UserId,
        MailboxId = x.MailboxId,
        Folder = x.Folder,
        UidValidity = x.UidValidity,
        Uid = x.Uid,
        InternetMessageId = x.InternetMessageId,
        ReferencesHeader = x.ReferencesHeader,
        FromName = x.FromName,
        FromAddress = x.FromAddress,
        ReplyToAddress = x.ReplyToAddress,
        To = x.To,
        Cc = x.Cc,
        Subject = x.Subject,
        SentAt = x.SentAt,
        TextBody = x.TextBody,
        HtmlBody = x.HtmlBody,
        IsRead = x.IsRead,
        SizeBytes = x.SizeBytes,
        IsPartial = x.IsPartial,
        Attachments = x.Attachments.OrderBy(a => a.Ordinal).Select(a => new MailAttachmentDto
        {
            Id = a.Id,
            Ordinal = a.Ordinal,
            FileName = a.FileName,
            ContentType = a.ContentType,
            SizeBytes = a.SizeBytes
        }).ToList(),
        CreatedAt = x.CreatedAt
    };

    private static readonly Func<MailMessage, MailMessageListItemDto> CompiledToListItem = ToListItemExpression.Compile();

    public static MailMessageListItemDto ToListItemDto(this MailMessage entity) => CompiledToListItem(entity);

    /// <summary>Teksten, en mails embedding beregnes ud fra (step 25): emnet, afsenderen og starten af teksten, højst maxChars tegn.</summary>
    public static string EmbeddingText(string subject, string fromName, string fromAddress, string body, int maxChars) =>
        $"{subject}\n{(fromName.Length > 0 ? $"{fromName} <{fromAddress}>" : fromAddress)}\n\n{body}".Truncate(maxChars);

    public static MailMessage ToEntity(this CreateMailMessageDto dto) => new()
    {
        UserId = dto.UserId,
        MailboxId = dto.MailboxId,
        Folder = dto.Folder,
        UidValidity = dto.UidValidity,
        Uid = dto.Uid,
        InternetMessageId = Limit(dto.InternetMessageId, 1000),
        ReferencesHeader = LimitReferences(dto.ReferencesHeader),
        FromName = Limit(dto.FromName, 200) ?? string.Empty,
        FromAddress = Limit(dto.FromAddress, 254) ?? string.Empty,
        ReplyToAddress = Limit(dto.ReplyToAddress, 254),
        To = dto.To.Take(100).ToList(),
        Cc = dto.Cc.Take(100).ToList(),
        Subject = Limit(dto.Subject, 1000) ?? string.Empty,
        SentAt = dto.SentAt,
        TextBody = Limit(dto.TextBody, MailMessageLimits.MaxTextChars) ?? string.Empty,
        HtmlBody = Limit(dto.HtmlBody, MailMessageLimits.MaxHtmlChars),
        Snippet = dto.TextBody.ToExcerpt(SnippetChars),
        IsRead = dto.IsRead,
        SizeBytes = dto.SizeBytes,
        IsPartial = dto.IsPartial,
        Attachments = dto.Attachments.Select(a => new MailAttachment
        {
            Ordinal = a.Ordinal,
            FileName = Limit(a.FileName, 255) ?? string.Empty,
            ContentType = Limit(a.ContentType, 200) ?? string.Empty,
            SizeBytes = a.SizeBytes
        }).ToList()
    };

    private static string? Limit(string? value, int max) => value is null || value.Length <= max ? value : value[..max];

    /// <summary>En lang tråd beholder de nyeste msg-id'er, som svar skal have med i References.</summary>
    private static string? LimitReferences(string? value)
    {
        if (value is null || value.Length <= 4000)
        {
            return value;
        }

        var ids = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var kept = new List<string>();
        var length = 0;
        for (var i = ids.Length - 1; i >= 0 && length + ids[i].Length + 1 <= 4000; i--)
        {
            kept.Insert(0, ids[i]);
            length += ids[i].Length + 1;
        }

        return string.Join(' ', kept);
    }
}
