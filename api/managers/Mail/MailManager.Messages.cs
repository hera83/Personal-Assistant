using api.Managers.Embeddings;
using api.Data.Models;
using api.Extensions;
using api.Infrastructure.Logging;
using api.Managers.Documents;
using api.Managers.Mail.Dtos;
using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.DocumentFolders;
using api.Repositories.DocumentFolders.Dtos;
using api.Repositories.MailMessages.Dtos;

namespace api.Managers.Mail;

/// <summary>
/// Mails for postkassens ejer (step 20): liste, søgning, læsning, sletning (flyttes til serverens papirkurv) og vedhæftninger, som hentes fra
/// serveren, når brugeren beder om dem. En vedhæftning gemmes kun i Dokumenter, når typen og størrelsen er tilladt (files.md regel 8).
/// </summary>
public partial class MailManager
{
    /// <summary>Den største vedhæftning, der hentes til download.</summary>
    public const long MaxDownloadBytes = 30L * 1024 * 1024;

    /// <summary>Mappen, vedhæftninger gemmes i, når der ikke er valgt en anden.</summary>
    public const string DefaultAttachmentFolder = "Dokumenthotel/Mail";

    public async Task<MailResultDto<MailMessagePageDto>> GetPageAsync(Guid userId, int skip, int take, bool unreadOnly, DateTime? sinceUtc,
        CancellationToken cancellationToken = default) =>
        await HasMailboxAsync(userId, cancellationToken)
            ? MailResultDto<MailMessagePageDto>.Success(await messages.GetPageAsync(userId, skip, take, unreadOnly, sinceUtc, cancellationToken))
            : NoMailbox<MailMessagePageDto>();

    /// <summary>Søgningen er hybrid med rollen Embeddings, når den kan bruges (step 25, managers/Embeddings/EmbeddingQuery).</summary>
    public async Task<MailResultDto<List<MailMessageListItemDto>>> SearchAsync(Guid userId, string query, int take,
        CancellationToken cancellationToken = default)
    {
        if (!await HasMailboxAsync(userId, cancellationToken))
        {
            return NoMailbox<List<MailMessageListItemDto>>();
        }

        var vector = await EmbeddingQuery.CreateAsync(query, modelRoles, adapters, voiceActivity, configuration, logger, cancellationToken);
        return MailResultDto<List<MailMessageListItemDto>>.Success(await messages.SearchAsync(userId, query, Math.Clamp(take, 1, 100), vector, cancellationToken));
    }

    public async Task<MailResultDto<MailMessageDto>> GetAsync(Guid userId, Guid mailId, CancellationToken cancellationToken = default)
    {
        if (!await HasMailboxAsync(userId, cancellationToken))
        {
            return NoMailbox<MailMessageDto>();
        }

        return await messages.GetByIdAsync(userId, mailId, cancellationToken) is { } message
            ? MailResultDto<MailMessageDto>.Success(message)
            : MailNotFound<MailMessageDto>();
    }

    public async Task<MailResultDto<bool>> SetReadAsync(Guid userId, Guid mailId, bool isRead, CancellationToken cancellationToken = default)
    {
        if (!await HasMailboxAsync(userId, cancellationToken))
        {
            return NoMailbox<bool>();
        }

        return await messages.SetReadAsync(userId, mailId, isRead, cancellationToken) ? MailResultDto<bool>.Success(true) : MailNotFound<bool>();
    }

    public async Task<MailResultDto<MailMessageDto>> DeleteAsync(Guid userId, Guid mailId, CancellationToken cancellationToken = default)
    {
        var connection = await OwnedConnectionAsync(userId, cancellationToken);
        if (connection is null)
        {
            return NoMailbox<MailMessageDto>();
        }

        var message = await messages.GetByIdAsync(userId, mailId, cancellationToken);
        if (message is null)
        {
            return MailNotFound<MailMessageDto>();
        }

        // Findes mailen ikke på serveren længere (false), er den allerede væk der, og den fjernes bare i appen.
        await mail.MoveToTrashAsync(ToConnection(connection), message.Folder, message.UidValidity, message.Uid, cancellationToken);
        await messages.DeleteAsync(userId, mailId, cancellationToken);
        logger.LogAudit("DeleteMail", $"MailMessage:{mailId}", userId.ToString());
        return MailResultDto<MailMessageDto>.Success(message);
    }

    public async Task<MailResultDto<MailAttachmentFileDto>> DownloadAttachmentAsync(Guid userId, Guid mailId, Guid attachmentId,
        CancellationToken cancellationToken = default)
    {
        var found = await FindAttachmentAsync(userId, mailId, attachmentId, cancellationToken);
        if (found.Error is not null)
        {
            return MailResultDto<MailAttachmentFileDto>.Fail(found.Error.Outcome, found.Error.Error!);
        }

        var (connection, message, attachment) = found.Value;
        var content = await mail.GetAttachmentAsync(ToConnection(connection!), message!.Folder, message.UidValidity, message.Uid, attachment!.Ordinal,
            MaxDownloadBytes, cancellationToken);
        return MailResultDto<MailAttachmentFileDto>.Success(new MailAttachmentFileDto
        {
            FileName = attachment.FileName,
            ContentType = content.ContentType,
            Content = content.Content,
            Length = content.Content.Length
        });
    }

    public async Task<MailResultDto<SavedAttachmentDto>> SaveAttachmentAsync(Guid userId, Guid mailId, Guid attachmentId, string? folderPath,
        CancellationToken cancellationToken = default)
    {
        var found = await FindAttachmentAsync(userId, mailId, attachmentId, cancellationToken);
        if (found.Error is not null)
        {
            return MailResultDto<SavedAttachmentDto>.Fail(found.Error.Outcome, found.Error.Error!);
        }

        // Vedhæftningen laves til Markdown som en upload (step 54). Typer, der altid afvises (billeder, gamle Office-formater, lyd, video, arkiver og programmer), hentes ikke.
        var (connection, message, attachment) = found.Value;
        if (DocumentFileHelper.RejectionFor(attachment!.FileName) is { } rejection)
        {
            return CannotSave(rejection);
        }

        if (attachment.SizeBytes > DocumentFileHelper.MaxUploadBytes)
        {
            return MailResultDto<SavedAttachmentDto>.Fail(MailOutcome.Conflict, "Vedhæftningen er større end 25 MB og kan ikke gemmes i Dokumenter.");
        }

        var (folder, error) = await EnsureFolderAsync(userId, string.IsNullOrWhiteSpace(folderPath) ? DefaultAttachmentFolder : folderPath.Trim(),
            cancellationToken);
        if (folder is null)
        {
            return MailResultDto<SavedAttachmentDto>.Fail(MailOutcome.Invalid, error ?? "Mappen findes ikke.", "Folder");
        }

        using var content = await mail.GetAttachmentAsync(ToConnection(connection!), message!.Folder, message.UidValidity, message.Uid,
            attachment.Ordinal, DocumentFileHelper.MaxUploadBytes, cancellationToken);
        if (content.Content.Length == 0)
        {
            return CannotSave("Vedhæftningen er tom.");
        }

        MarkdownConversionResult converted;
        try
        {
            converted = DocumentFileHelper.ToMarkdown(content.Content, attachment.FileName);
        }
        catch (ConversionException ex)
        {
            return CannotSave(ex.Message);
        }

        var taken = (await files.GetInFolderAsync(userId, folder.Id, cancellationToken)).Select(x => x.Name)
            .Concat((await folders.GetChildrenAsync(userId, folder.Id, cancellationToken)).Select(x => x.Name));
        var name = DocumentPath.UniqueName(SafeName(attachment.FileName), taken, isFile: true);
        var convertedFrom = DocumentFileHelper.ConvertedFrom(attachment.FileName);
        var warnings = converted.Warnings.ToList();
        await using var markdown = DocumentFileHelper.MarkdownStream(converted.Markdown);
        var created = await files.CreateAsync(userId, new CreateDocumentFileDto
        {
            FolderId = folder.Id,
            Name = name,
            OriginalFileName = attachment.FileName,
            ContentType = DocumentFileHelper.MarkdownContentType,
            Extension = DocumentFileHelper.MarkdownExtension,
            Source = DocumentSource.Mail,
            Content = markdown,
            ConvertedFrom = convertedFrom,
            ConversionWarnings = warnings
        }, cancellationToken);
        var paths = await folders.GetPathsAsync(userId, [folder.Id], cancellationToken);
        return MailResultDto<SavedAttachmentDto>.Success(new SavedAttachmentDto
        {
            FileId = created.Id,
            Path = DocumentPath.Combine(paths.GetValueOrDefault(folder.Id, string.Empty), created.Name),
            ConvertedFrom = convertedFrom,
            Warnings = warnings
        });
    }

    /// <summary>Vedhæftningen kan ikke laves om til Markdown: forklaringen, det der kan gemmes, og at den kan hentes i stedet.</summary>
    private static MailResultDto<SavedAttachmentDto> CannotSave(string reason) =>
        MailResultDto<SavedAttachmentDto>.Fail(MailOutcome.Conflict,
            $"{reason} Filer i Dokumenter er Markdown, og vedhæftninger, der kan gemmes, er {DocumentFileHelper.UploadTypesText}. Hent vedhæftningen i stedet.");

    private sealed record FailedLookup(MailOutcome Outcome, string? Error);

    private async Task<((Repositories.Mailboxes.Dtos.MailboxConnectionDto? Connection, MailMessageDto? Message, MailAttachmentDto? Attachment) Value,
        FailedLookup? Error)> FindAttachmentAsync(Guid userId, Guid mailId, Guid attachmentId, CancellationToken cancellationToken)
    {
        var connection = await OwnedConnectionAsync(userId, cancellationToken);
        if (connection is null)
        {
            return ((null, null, null), new FailedLookup(MailOutcome.NoMailbox, NoMailbox<bool>().Error));
        }

        var message = await messages.GetByIdAsync(userId, mailId, cancellationToken);
        var attachment = message?.Attachments.FirstOrDefault(x => x.Id == attachmentId);
        return message is null || attachment is null
            ? ((null, null, null), new FailedLookup(MailOutcome.NotFound, message is null ? "Mailen findes ikke." : "Vedhæftningen findes ikke."))
            : ((connection, message, attachment), null);
    }

    /// <summary>Navnet i Dokumenter: vedhæftningens navn med endelsen .md (step 54), når det er gyldigt, ellers "Vedhæftning.md".</summary>
    private static string SafeName(string fileName)
    {
        var name = DocumentFileHelper.MarkdownName(Path.GetFileName(fileName.Replace('\\', '/')));
        return DocumentNames.Validate(name, isFile: true) is null ? name : "Vedhæftning" + DocumentFileHelper.MarkdownExtension;
    }

    /// <summary>Finder mapperne i stien og opretter dem, der mangler (som leverancerne, step 16).</summary>
    private async Task<(DocumentFolderDto? Folder, string? Error)> EnsureFolderAsync(Guid userId, string path, CancellationToken cancellationToken)
    {
        var names = DocumentPath.Split(path);
        if (names.Count == 0 || !DocumentRoots.TryParse(names[0], out var root))
        {
            return (null, "Stien skal starte med Dokumenthotel, Møder eller Projekter.");
        }

        var current = (await folders.EnsureRootsAsync(userId, cancellationToken)).First(x => x.Root == root);
        foreach (var name in names.Skip(1))
        {
            var existing = (await folders.GetChildrenAsync(userId, current.Id, cancellationToken))
                .FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                current = existing;
                continue;
            }

            if (DocumentNames.Validate(name, isFile: false) is { } error)
            {
                return (null, error);
            }

            var created = await folders.CreateAsync(userId, current.Id, name.Trim(), cancellationToken);
            if (created is null)
            {
                return (null, "Mappen findes ikke.");
            }

            current = created;
        }

        return (current, null);
    }
}
