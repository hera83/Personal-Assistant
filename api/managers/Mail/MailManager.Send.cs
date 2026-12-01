using api.Infrastructure.Logging;
using api.Managers.Mail.Dtos;
using api.Repositories.Mailboxes.Dtos;
using api.Services.Mail.Dtos.Smtp;

namespace api.Managers.Mail;

/// <summary>
/// Afsendelse (step 20): fra ejerens postkasse med en kopi i Sendt, og fra Systemets afsender uden kopi (Glemt adgangskode? og deling for brugere
/// uden egen postkasse). Vedhæftninger er filer fra brugerens dokumenter. Afsendte mails står i adgangsloggen med id'et, aldrig modtagere og emne.
/// </summary>
public partial class MailManager
{
    public const int MaxSubjectChars = 500;
    public const int MaxBodyChars = 100_000;
    public const int MaxAttachments = 10;

    public async Task<MailResultDto<SentMailResultDto>> SendAsync(Guid userId, SendMailDto dto, CancellationToken cancellationToken = default)
    {
        var connection = await mailboxes.GetConnectionAsync(cancellationToken);
        var asOwner = connection is { IsActive: true } && connection.OwnerUserId == userId;
        var asSystem = !asOwner && dto.AllowSystemSender && connection is { IsActive: true, IsSystemSender: true };
        if (!asOwner && !asSystem)
        {
            return MailResultDto<SentMailResultDto>.Fail(MailOutcome.NoMailbox,
                "Der er ingen postkasse at sende fra. En administrator kan sætte assistentens postkasse op under Indstillinger → Postkasse.");
        }

        var (to, toError) = MailAddresses.Parse(dto.To);
        if (toError is not null || to.Count == 0)
        {
            return MailResultDto<SentMailResultDto>.Fail(MailOutcome.Invalid, toError ?? "Skriv mindst én modtager.", nameof(dto.To));
        }

        var (cc, ccError) = MailAddresses.Parse(dto.Cc);
        if (ccError is not null)
        {
            return MailResultDto<SentMailResultDto>.Fail(MailOutcome.Invalid, ccError, nameof(dto.Cc));
        }

        var replyTo = asSystem && MailAddresses.IsValid(dto.ReplyTo?.Trim()) ? dto.ReplyTo!.Trim() : null;
        var (documentIds, pathError) = await ResolveDocumentsAsync(userId, dto.DocumentFileIds, dto.DocumentPaths, cancellationToken);
        if (pathError is not null)
        {
            return MailResultDto<SentMailResultDto>.Fail(MailOutcome.NotFound, pathError, "DocumentPaths");
        }

        return await SendAsync(userId, connection!, new OutgoingMailDto
        {
            To = to,
            Cc = cc.Where(x => !to.Contains(x, StringComparer.OrdinalIgnoreCase)).ToList(),
            ReplyTo = replyTo,
            Subject = dto.Subject,
            Body = dto.Body,
            SaveToSent = asOwner
        }, documentIds, asOwner ? "SendMail" : "SendMailAsSystem", cancellationToken);
    }

    public async Task<MailResultDto<SentMailResultDto>> ReplyAsync(Guid userId, Guid mailId, ReplyMailDto reply, CancellationToken cancellationToken = default)
    {
        var connection = await OwnedConnectionAsync(userId, cancellationToken);
        if (connection is null)
        {
            return NoMailbox<SentMailResultDto>();
        }

        var original = await messages.GetByIdAsync(userId, mailId, cancellationToken);
        if (original is null)
        {
            return MailNotFound<SentMailResultDto>();
        }

        if (string.IsNullOrWhiteSpace(reply.Body))
        {
            return MailResultDto<SentMailResultDto>.Fail(MailOutcome.Invalid, "Skriv svaret.", nameof(reply.Body));
        }

        var (documentIds, pathError) = await ResolveDocumentsAsync(userId, reply.DocumentFileIds, reply.DocumentPaths, cancellationToken);
        if (pathError is not null)
        {
            return MailResultDto<SentMailResultDto>.Fail(MailOutcome.NotFound, pathError, "DocumentPaths");
        }

        var (to, cc) = MailReplies.Recipients(original, connection.Address, reply.ReplyAll);
        if (!MailAddresses.IsValid(to.FirstOrDefault()))
        {
            return MailResultDto<SentMailResultDto>.Fail(MailOutcome.Conflict, "Mailen har ingen afsender, der kan svares til.");
        }

        return await SendAsync(userId, connection, new OutgoingMailDto
        {
            To = to,
            Cc = cc,
            Subject = MailReplies.Subject(original.Subject),
            Body = reply.Body.Trim() + "\n\n" + MailReplies.Quote(original, time.LocalTimeZone),
            InReplyTo = original.InternetMessageId,
            References = MailReplies.References(original),
            SaveToSent = true
        }, documentIds, "SendMail", cancellationToken);
    }

    public async Task<MailResultDto<SentMailResultDto>> SendSystemAsync(SystemMailDto dto, CancellationToken cancellationToken = default)
    {
        var connection = await mailboxes.GetConnectionAsync(cancellationToken);
        if (connection is not { IsActive: true, IsSystemSender: true })
        {
            return MailResultDto<SentMailResultDto>.Fail(MailOutcome.NoMailbox, "Der er ingen Systemets afsender under Indstillinger → Postkasse.");
        }

        if (!MailAddresses.IsValid(dto.To?.Trim()))
        {
            return MailResultDto<SentMailResultDto>.Fail(MailOutcome.Invalid, "Modtageren er ikke en gyldig mailadresse.", nameof(dto.To));
        }

        // Systemets mails (fx et link til at nulstille adgangskoden) lægges aldrig i Sendt, hvor postkassens ejer kunne se dem.
        return await SendAsync(Guid.Empty, connection, new OutgoingMailDto
        {
            To = [dto.To!.Trim()],
            Subject = dto.Subject,
            Body = dto.Body,
            SaveToSent = false
        }, [], "SendSystemMail", cancellationToken);
    }

    private async Task<MailResultDto<SentMailResultDto>> SendAsync(Guid userId, MailboxConnectionDto connection, OutgoingMailDto mailToSend,
        IReadOnlyCollection<Guid> documentFileIds, string auditAction, CancellationToken cancellationToken)
    {
        mailToSend.Subject = string.Join(' ', mailToSend.Subject.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (mailToSend.Subject.Length == 0 || mailToSend.Subject.Length > MaxSubjectChars)
        {
            return MailResultDto<SentMailResultDto>.Fail(MailOutcome.Invalid, $"Skriv et emne på højst {MaxSubjectChars} tegn.", "Subject");
        }

        mailToSend.Body = mailToSend.Body.ReplaceLineEndings("\n").Trim();
        if (mailToSend.Body.Length > MaxBodyChars)
        {
            return MailResultDto<SentMailResultDto>.Fail(MailOutcome.Invalid, $"Teksten må højst være {MaxBodyChars:N0} tegn.", "Body");
        }

        var ids = documentFileIds.Distinct().ToList();
        if (ids.Count > MaxAttachments)
        {
            return MailResultDto<SentMailResultDto>.Fail(MailOutcome.Invalid, $"Højst {MaxAttachments} vedhæftninger.", "DocumentFileIds");
        }

        var documents = ids.Count == 0 ? [] : await files.GetByIdsAsync(userId, ids, cancellationToken);
        if (documents.Count != ids.Count)
        {
            return MailResultDto<SentMailResultDto>.Fail(MailOutcome.NotFound, "En af vedhæftningerne findes ikke i Dokumenter.", "DocumentFileIds");
        }

        if (documents.Sum(x => x.SizeBytes) > DocumentFileHelperLimit)
        {
            return MailResultDto<SentMailResultDto>.Fail(MailOutcome.Invalid, "Vedhæftningerne må højst fylde 25 MB tilsammen.", "DocumentFileIds");
        }

        if (mailToSend.Body.Length == 0 && documents.Count == 0)
        {
            return MailResultDto<SentMailResultDto>.Fail(MailOutcome.Invalid, "Skriv en tekst, eller vedhæft et dokument.", "Body");
        }

        var streams = new List<Stream>();
        try
        {
            foreach (var document in documents)
            {
                var content = await files.GetContentAsync(userId, document.Id, cancellationToken);
                if (content is null || !File.Exists(content.AbsolutePath))
                {
                    return MailResultDto<SentMailResultDto>.Fail(MailOutcome.NotFound, $"Filen {document.Name} findes ikke længere.", "DocumentFileIds");
                }

                var stream = File.OpenRead(content.AbsolutePath);
                streams.Add(stream);
                mailToSend.Attachments.Add(new OutgoingAttachmentDto { FileName = document.Name, ContentType = document.ContentType, Content = stream });
            }

            mailToSend.Id = Guid.CreateVersion7();
            var sent = await mail.SendAsync(ToConnection(connection), mailToSend, cancellationToken);
            logger.LogAudit(auditAction, $"SentMail:{mailToSend.Id}", userId == Guid.Empty ? "system" : userId.ToString());
            return MailResultDto<SentMailResultDto>.Success(new SentMailResultDto
            {
                SentMailId = mailToSend.Id,
                From = connection.Address,
                To = mailToSend.To,
                Cc = mailToSend.Cc,
                Subject = mailToSend.Subject,
                Attachments = documents.Select(x => x.Name).ToList(),
                SavedToSent = sent.SavedToSent,
                Note = sent.SentFolderNote
            });
        }
        finally
        {
            foreach (var stream in streams)
            {
                await stream.DisposeAsync();
            }
        }
    }

    private const long DocumentFileHelperLimit = Extensions.DocumentFileHelper.MaxUploadBytes;

    /// <summary>Id'erne og stierne til filer i brugerens dokumenter. En sti er mappens sti og filens navn, fx "Dokumenthotel/Noter/Plan.md".</summary>
    private async Task<(List<Guid> Ids, string? Error)> ResolveDocumentsAsync(Guid userId, IEnumerable<Guid> ids, IEnumerable<string> paths,
        CancellationToken cancellationToken)
    {
        var result = ids.ToList();
        foreach (var path in paths.Select(x => x.Trim()).Where(x => x.Length > 0))
        {
            var names = Repositories.DocumentFolders.DocumentPath.Split(path);
            var folder = names.Count < 2
                ? null
                : await folders.ResolvePathAsync(userId, Repositories.DocumentFolders.DocumentPath.Combine(names.Take(names.Count - 1)), cancellationToken);
            var file = folder is null
                ? null
                : (await files.GetInFolderAsync(userId, folder.Id, cancellationToken)).FirstOrDefault(x => string.Equals(x.Name, names[^1], StringComparison.OrdinalIgnoreCase));
            if (file is null)
            {
                return ([], $"Filen {path} findes ikke i Dokumenter.");
            }

            result.Add(file.Id);
        }

        return (result.Distinct().ToList(), null);
    }
}
