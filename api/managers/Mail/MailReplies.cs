using System.Globalization;
using api.Repositories.MailMessages.Dtos;

namespace api.Managers.Mail;

/// <summary>
/// Svar på en mail (ren hjælper): emnet med "Sv: ", citatet af den oprindelige mail i dansk tid, modtagerne (afsenderen eller Reply-To, og ved
/// Svar til alle de øvrige modtagere uden postkassens egen adresse) og tråden (In-Reply-To og References).
/// </summary>
public static class MailReplies
{
    public const int MaxQuotedLines = 200;

    private static readonly string[] Prefixes = ["sv:", "re:", "aw:", "vs:"];

    public static string Subject(string original)
    {
        var subject = original.Trim();
        return Prefixes.Any(x => subject.StartsWith(x, StringComparison.OrdinalIgnoreCase)) ? subject : $"Sv: {subject}".TrimEnd();
    }

    /// <summary>"Den 27. november 2026 kl. 10.15 skrev Navn &lt;adresse&gt;:" og den oprindelige tekst med "&gt; " foran hver linje.</summary>
    public static string Quote(MailMessageDto original, TimeZoneInfo timeZone)
    {
        var danish = CultureInfo.GetCultureInfo("da-DK");
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(original.SentAt, DateTimeKind.Utc), timeZone);
        var lines = original.TextBody.ReplaceLineEndings("\n").Split('\n');
        var quoted = lines.Take(MaxQuotedLines).Select(x => x.Length == 0 ? ">" : "> " + x).ToList();
        if (lines.Length > MaxQuotedLines)
        {
            quoted.Add("> …");
        }

        return $"Den {local.ToString("d. MMMM yyyy 'kl.' HH.mm", danish)} skrev {MailAddresses.Format(original.FromName, original.FromAddress)}:\n" +
               string.Join('\n', quoted);
    }

    /// <summary>
    /// Modtagerne af svaret: afsenderen (eller Reply-To), også når det er postkassen selv. Ved Svar til alle de øvrige modtagere som Cc uden
    /// postkassens egen adresse og dubletter.
    /// </summary>
    public static (List<string> To, List<string> Cc) Recipients(MailMessageDto original, string ownAddress, bool replyAll)
    {
        var to = string.IsNullOrWhiteSpace(original.ReplyToAddress) ? original.FromAddress : original.ReplyToAddress!;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ownAddress, to };
        var cc = new List<string>();
        if (replyAll)
        {
            foreach (var recipient in original.To.Concat(original.Cc))
            {
                if (seen.Add(MailAddresses.AddressOf(recipient)))
                {
                    cc.Add(recipient);
                }
            }
        }

        return ([to], cc);
    }

    /// <summary>References til svaret: den oprindelige mails References og dens Message-ID, højst de sidste 20.</summary>
    public static List<string> References(MailMessageDto original)
    {
        var references = (original.ReferencesHeader ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        if (!string.IsNullOrWhiteSpace(original.InternetMessageId))
        {
            references.Add(original.InternetMessageId);
        }

        return references.Distinct(StringComparer.Ordinal).TakeLast(20).ToList();
    }
}
