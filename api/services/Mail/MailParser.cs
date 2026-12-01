using api.Services.Mail.Dtos.Imap;
using MimeKit;
using MimeKit.IO;
using MimeKit.Text;

namespace api.Services.Mail;

/// <summary>
/// Læser en mail fra serveren med MimeKit (ren hjælper): afsender, modtagere, emne, dato, tekst (også fra HTML), HTML og vedhæftningerne i
/// den rækkefølge, MimeKit giver dem (MimeMessage.Attachments), så en vedhæftning kan findes igen ud fra sit nummer. Vedhæftningerne åbnes
/// aldrig: kun navn, type og størrelse læses.
/// </summary>
public static class MailParser
{
    public static FetchedMailDto FromMessage(long uid, MimeMessage message, bool seen, long size, DateTimeOffset? internalDate)
    {
        var mail = FromHeaders(uid, message, seen, size, internalDate, partial: false);
        mail.HtmlBody = message.HtmlBody;
        mail.TextBody = message.TextBody is { } text && !string.IsNullOrWhiteSpace(text)
            ? Normalize(text)
            : mail.HtmlBody is { } html ? HtmlToPlainText(html) : string.Empty;

        var ordinal = 0;
        foreach (var entity in message.Attachments)
        {
            mail.Attachments.Add(new FetchedAttachmentDto
            {
                Ordinal = ordinal,
                FileName = AttachmentName(entity, ordinal),
                ContentType = entity.ContentType.MimeType,
                SizeBytes = DecodedSize(entity)
            });
            ordinal++;
        }

        return mail;
    }

    /// <summary>En mail over grænsen: kun headerne er hentet.</summary>
    public static FetchedMailDto FromHeaderList(long uid, HeaderList headers, bool seen, long size, DateTimeOffset? internalDate)
    {
        // En ny MimeMessage har selv tomme headere (fx Subject), så headerne læses som en mail uden indhold.
        using var stream = new MemoryStream();
        headers.WriteTo(stream);
        stream.Write([(byte)'\r', (byte)'\n']);
        stream.Position = 0;
        using var message = MimeMessage.Load(stream);

        var mail = FromHeaders(uid, message, seen, size, internalDate, partial: true);
        mail.TextBody = $"(Mailen er for stor til at blive hentet: {size / 1024d / 1024d:0.0} MB. Åbn den i postkassen.)";
        return mail;
    }

    /// <summary>Navnet på en vedhæftning. En vedhæftet mail hedder emnet med .eml, og en uden navn "vedhæftning-&lt;nr&gt;".</summary>
    public static string AttachmentName(MimeEntity entity, int ordinal)
    {
        var name = entity switch
        {
            MimePart part => part.FileName,
            MessagePart messagePart => string.IsNullOrWhiteSpace(messagePart.Message?.Subject) ? "mail.eml" : messagePart.Message.Subject + ".eml",
            _ => null
        };
        name = string.IsNullOrWhiteSpace(name) ? $"vedhæftning-{ordinal + 1}" : Path.GetFileName(name.Replace('\\', '/')).Trim();
        return name.Length > 255 ? name[..255] : name;
    }

    /// <summary>Skriver vedhæftningens afkodede indhold til stream.</summary>
    public static void WriteContent(MimeEntity entity, Stream stream)
    {
        switch (entity)
        {
            case MimePart part when part.Content is not null:
                part.Content.DecodeTo(stream);
                break;
            case MessagePart messagePart when messagePart.Message is not null:
                messagePart.Message.WriteTo(stream);
                break;
        }
    }

    /// <summary>HTML til tekst for en mail uden tekstdel, så sprogmodellen og søgningen har noget at læse.</summary>
    public static string HtmlToPlainText(string html) => Normalize(new HtmlToText().Convert(html));

    /// <summary>"Navn &lt;adresse&gt;" eller bare adressen.</summary>
    public static string Format(MailboxAddress address) =>
        string.IsNullOrWhiteSpace(address.Name) ? address.Address : $"{address.Name} <{address.Address}>";

    private static FetchedMailDto FromHeaders(long uid, MimeMessage message, bool seen, long size, DateTimeOffset? internalDate, bool partial)
    {
        var from = message.From.Mailboxes.FirstOrDefault() ?? message.Sender;
        return new FetchedMailDto
        {
            Uid = uid,
            IsSeen = seen,
            SizeBytes = size,
            IsPartial = partial,
            MessageId = message.MessageId,
            References = message.References.Count == 0 ? null : string.Join(' ', message.References),
            FromName = from?.Name ?? string.Empty,
            FromAddress = from?.Address ?? string.Empty,
            ReplyToAddress = message.ReplyTo.Mailboxes.FirstOrDefault()?.Address,
            To = message.To.Mailboxes.Select(Format).ToList(),
            Cc = message.Cc.Mailboxes.Select(Format).ToList(),
            Subject = message.Subject ?? string.Empty,
            SentAtUtc = SentAt(message, internalDate)
        };
    }

    /// <summary>Headeren Date, medmindre den mangler eller ligger mere end en dag ude i fremtiden. Så tidspunktet, serveren modtog mailen.</summary>
    private static DateTime SentAt(MimeMessage message, DateTimeOffset? internalDate)
    {
        var received = internalDate?.UtcDateTime;
        var date = message.Headers.Contains(HeaderId.Date) && message.Date.Year > 1970 ? message.Date.UtcDateTime : (DateTime?)null;
        if (date is not null && date <= DateTime.UtcNow.AddDays(1))
        {
            return DateTime.SpecifyKind(date.Value, DateTimeKind.Utc);
        }

        return DateTime.SpecifyKind(received ?? DateTime.UtcNow, DateTimeKind.Utc);
    }

    private static long DecodedSize(MimeEntity entity)
    {
        using var measure = new MeasuringStream();
        WriteContent(entity, measure);
        return measure.Length;
    }

    /// <summary>LF som linjeskift og højst to tomme linjer i træk.</summary>
    private static string Normalize(string text)
    {
        var lines = text.ReplaceLineEndings("\n").Split('\n').Select(x => x.TrimEnd());
        var result = new List<string>();
        var empty = 0;
        foreach (var line in lines)
        {
            empty = line.Length == 0 ? empty + 1 : 0;
            if (empty <= 2)
            {
                result.Add(line);
            }
        }

        return string.Join('\n', result).Trim();
    }
}
