using System.Text;

namespace api.Managers.Conversations;

/// <summary>
/// Deler svaret i sætninger, mens det streames, så den første sætning kan læses op, før hele svaret er skrevet (tale-spiket, step 02).
/// Ren hjælper: den eneste tilstand er teksten, der endnu ikke er en hel sætning. Et punktum slutter ikke sætningen efter danske
/// forkortelser (kl., fx, ca.) og før et lille bogstav ("24. december"). Kodeblokke holdes samlet, så de kan springes over.
/// </summary>
public sealed class SpeechSentenceSplitter
{
    /// <summary>En sætning uden punktum læses op, når den bliver så lang, ved det sidste komma eller mellemrum.</summary>
    public const int MaxSentenceLength = 250;

    private const string CodeFence = "```";

    // Forkortelser med små bogstaver og uden det sidste punktum.
    private static readonly HashSet<string> Abbreviations = new(StringComparer.Ordinal)
    {
        "kl", "fx", "f.eks", "ca", "nr", "bl.a", "dvs", "osv", "evt", "mht", "vedr", "jf", "tlf", "pkt", "stk", "inkl", "ekskl",
        "mio", "mia", "kr", "hhv", "mv", "o.l", "pga", "pct", "ifm", "iflg", "sml", "ang", "adr", "hr", "fr", "dr", "prof", "st",
        "e.g", "i.e", "etc", "vs", "jr", "sr"
    };

    private readonly StringBuilder _buffer = new();

    /// <summary>Tilføjer et stykke af svaret og giver de sætninger, der nu er hele.</summary>
    public IReadOnlyList<string> Add(string text)
    {
        _buffer.Append(text);
        return Take(final: false);
    }

    /// <summary>Giver resten som sidste sætning (svaret er færdigt, eller et værktøj skal køre).</summary>
    public IReadOnlyList<string> Flush() => Take(final: true);

    private List<string> Take(bool final)
    {
        var sentences = new List<string>();
        while (_buffer.Length > 0)
        {
            var text = _buffer.ToString();
            var end = FindEnd(text, final);
            if (end <= 0)
            {
                break;
            }

            var sentence = text[..end].Trim();
            _buffer.Remove(0, end);
            if (sentence.Length > 0)
            {
                sentences.Add(sentence);
            }
        }

        if (final)
        {
            var rest = _buffer.ToString().Trim();
            _buffer.Clear();
            if (rest.Length > 0)
            {
                sentences.Add(rest);
            }
        }

        return sentences;
    }

    /// <summary>Indekset lige efter den første hele sætning, eller -1, når der skal mere tekst til.</summary>
    private static int FindEnd(string text, bool final)
    {
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '`' && string.CompareOrdinal(text, i, CodeFence, 0, CodeFence.Length) == 0)
            {
                // Teksten før kodeblokken er en sætning for sig. Selve blokken er færdig ved linjen med det lukkende hegn.
                if (i > 0)
                {
                    return i;
                }

                var close = text.IndexOf(CodeFence, CodeFence.Length, StringComparison.Ordinal);
                if (close < 0)
                {
                    return final ? text.Length : -1;
                }

                var lineEnd = text.IndexOf('\n', close + CodeFence.Length);
                return lineEnd >= 0 ? lineEnd + 1 : final ? text.Length : -1;
            }

            if (c == '\n')
            {
                return i + 1;
            }

            if (c is '!' or '?')
            {
                var after = SkipClosers(text, i + 1, ".!?");
                if (after == text.Length)
                {
                    return final ? text.Length : -1;
                }

                if (char.IsWhiteSpace(text[after]))
                {
                    return after;
                }

                continue;
            }

            if (c == '.')
            {
                var after = SkipClosers(text, i + 1, ".");
                if (after == text.Length)
                {
                    return final ? text.Length : -1;
                }

                // Ingen mellemrum efter punktummet: et tal (1.000), en adresse (dr.dk) eller en forkortelse (f.eks).
                if (!char.IsWhiteSpace(text[after]))
                {
                    continue;
                }

                var next = after;
                while (next < text.Length && text[next] is ' ' or '\t')
                {
                    next++;
                }

                if (next == text.Length)
                {
                    return final ? text.Length : -1;
                }

                if (text[next] is '\n' or '\r')
                {
                    return after;
                }

                var word = WordBefore(text, i);
                var isListNumber = word.Length == 0 && IsNumberAtStart(text, i);
                if (Abbreviations.Contains(word) || (word.Length == 1 && char.IsLetter(word[0])) || isListNumber || char.IsLower(text[next]))
                {
                    continue;
                }

                return after;
            }
        }

        if (text.Length > MaxSentenceLength)
        {
            var comma = text.LastIndexOf(", ", MaxSentenceLength, StringComparison.Ordinal);
            if (comma > MaxSentenceLength / 4)
            {
                return comma + 1;
            }

            var space = text.LastIndexOf(' ', MaxSentenceLength);
            return space > MaxSentenceLength / 4 ? space : MaxSentenceLength;
        }

        return -1;
    }

    /// <summary>Springer flere tegn af samme slags og afsluttende anførselstegn og parenteser over ("..." og "?!").</summary>
    private static int SkipClosers(string text, int index, string punctuation)
    {
        while (index < text.Length && (punctuation.Contains(text[index]) || text[index] is '"' or '\'' or '»' or '”' or ')' or ']'))
        {
            index++;
        }

        return index;
    }

    /// <summary>Ordet (bogstaver og punktummer) lige før punktummet med små bogstaver, fx "kl" eller "f.eks".</summary>
    private static string WordBefore(string text, int dot)
    {
        var start = dot;
        while (start > 0 && (char.IsLetter(text[start - 1]) || text[start - 1] == '.'))
        {
            start--;
        }

        return text[start..dot].Trim('.').ToLowerInvariant();
    }

    /// <summary>Et tal først i sætningen før punktummet, fx "1." i en nummereret liste.</summary>
    private static bool IsNumberAtStart(string text, int dot)
    {
        var start = dot;
        while (start > 0 && char.IsDigit(text[start - 1]))
        {
            start--;
        }

        return start < dot && text[..start].Trim().Length == 0;
    }
}
