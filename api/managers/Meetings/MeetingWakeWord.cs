using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace api.Managers.Meetings;

/// <summary>
/// Aktiveringsnavnet i den løbende transskription (tale-spiket, step 02): navnet skal stå i starten af en sætning (som første ord eller
/// efter fyldord som "okay" og "hej") og efterfølges af et spørgsmål eller en ordre, så det ikke udløses, når deltagerne taler om
/// assistenten ("Det var Mettes idé", "Spørg Mette senere", "Mette er god til det"). Spørgsmålet er resten af sætningen og evt. næste
/// sætning, når navnet står alene ("Mette. Hvad var det sidste punkt?"). Ren hjælper.
/// </summary>
public static partial class MeetingWakeWord
{
    private static readonly HashSet<string> Fillers = new(StringComparer.Ordinal)
    {
        "okay", "ok", "hej", "hey", "hallo", "og", "så", "nå", "ja", "nej", "men", "kære", "godt", "du"
    };

    private static readonly HashSet<string> QuestionWords = new(StringComparer.Ordinal)
    {
        "hvad", "hvem", "hvor", "hvornår", "hvordan", "hvorfor", "hvilken", "hvilket", "hvilke", "hvormange"
    };

    /// <summary>Ord, der starter et spørgsmål, når "du" kommer lige efter ("kan du", "har du").</summary>
    private static readonly HashSet<string> Modals = new(StringComparer.Ordinal)
    {
        "kan", "kunne", "vil", "ville", "gider", "må", "skal", "er", "har", "ved", "husker", "hørte", "fik"
    };

    private static readonly HashSet<string> Imperatives = new(StringComparer.Ordinal)
    {
        "opsummer", "opsumér", "opsummere", "sig", "fortæl", "find", "lav", "skriv", "husk", "noter", "notér", "gentag", "læs", "tjek",
        "giv", "forklar", "beregn", "regn", "søg", "slå", "vis", "hjælp", "send", "marker", "markér", "stop", "start", "svar", "lyt",
        "hent", "åbn", "opret", "tilføj", "ret", "slet", "list"
    };

    /// <summary>Spørgsmålet til assistenten, når navnet bliver sagt til den, ellers null.</summary>
    public static string? FindQuestion(string transcript, string wakeWord, int maxDistance = 0)
    {
        var nameTokens = Tokens(wakeWord);
        if (nameTokens.Count == 0 || string.IsNullOrWhiteSpace(transcript))
        {
            return null;
        }

        var sentences = Sentences().Matches(transcript).Select(x => x.Value.Trim()).Where(x => x.Length > 0).ToList();
        for (var s = 0; s < sentences.Count; s++)
        {
            var words = WordMatches().Matches(sentences[s]).ToList();
            var tokens = words.Select(x => Normalize(x.Value)).ToList();
            var position = NamePosition(tokens, nameTokens, maxDistance);
            if (position < 0)
            {
                continue;
            }

            var afterName = position + nameTokens.Count;
            var rest = afterName < words.Count ? sentences[s][words[afterName].Index..].Trim() : string.Empty;
            var restTokens = tokens.Skip(afterName).ToList();

            // Navnet alene ("Mette." eller "Mette?"): spørgsmålet er næste sætning.
            if (restTokens.Count == 0 && s + 1 < sentences.Count)
            {
                rest = string.Join(' ', sentences.Skip(s + 1));
                restTokens = Tokens(rest);
            }

            if (restTokens.Count >= 2 && IsQuestionOrOrder(rest, restTokens))
            {
                var following = afterName < words.Count ? string.Join(' ', sentences.Skip(s + 1)) : string.Empty;
                return (rest + (following.Length > 0 ? " " + following : string.Empty)).Trim();
            }
        }

        return null;
    }

    /// <summary>Hvor navnet starter i sætningen: som første ord eller kun med fyldord før sig inden for de første tre ord. -1 ellers.</summary>
    private static int NamePosition(List<string> tokens, List<string> name, int maxDistance)
    {
        for (var start = 0; start < Math.Min(3, tokens.Count); start++)
        {
            if (start + name.Count > tokens.Count)
            {
                break;
            }

            if (Enumerable.Range(0, name.Count).All(i => Matches(tokens[start + i], name[i], maxDistance)))
            {
                return tokens.Take(start).All(Fillers.Contains) ? start : -1;
            }
        }

        return -1;
    }

    private static bool IsQuestionOrOrder(string rest, List<string> tokens) =>
        rest.TrimEnd().EndsWith('?') ||
        QuestionWords.Contains(tokens[0]) ||
        (Modals.Contains(tokens[0]) && tokens.Count > 1 && tokens[1] is "du" or "i") ||
        Imperatives.Contains(tokens[0]);

    private static bool Matches(string word, string name, int maxDistance) =>
        word == name || (maxDistance > 0 && name.Length >= 4 && Distance(word, name) <= maxDistance);

    private static List<string> Tokens(string text) => WordMatches().Matches(text).Select(x => Normalize(x.Value)).ToList();

    private static string Normalize(string word) => word.ToLower(CultureInfo.GetCultureInfo("da-DK")).Normalize(NormalizationForm.FormC);

    /// <summary>Levenshtein-afstanden mellem to ord.</summary>
    private static int Distance(string a, string b)
    {
        var previous = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var current = new int[b.Length + 1];
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            }

            previous = current;
        }

        return previous[b.Length];
    }

    [GeneratedRegex(@"[^.!?]+[.!?]*")]
    private static partial Regex Sentences();

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex WordMatches();
}
