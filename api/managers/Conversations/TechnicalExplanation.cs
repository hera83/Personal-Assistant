using System.Text;
using System.Text.RegularExpressions;
using api.Repositories.People.Dtos;

namespace api.Managers.Conversations;

/// <summary>
/// Brugerens forklaring (step 85): forklarer brugeren, hvordan en opgave skal løses med en ekstern server (»Du skal bruge Dexcom til at hente hendes
/// målinger for de sidste 24 timer.«), gemmer samtalen forklaringen som en teknisk note på personen, så assistenten ikke skal have den forklaret igen.
/// En sætning er en forklaring, når den nævner en MCP-server eller en af dens funktioner, siger, hvordan noget gøres (brug, kald, via, ligger i, du
/// skal …), og ikke er et spørgsmål. Sætningerne lige efter med samme slags ord kommer med (»Find hende først i listen. Hent så målingerne.«).
/// Én note pr. server og person, som rettes, når brugeren forklarer det igen. Ren hjælper.
/// </summary>
public static partial class TechnicalExplanation
{
    /// <summary>Så lang må forklaringen højst være i noten.</summary>
    public const int MaxChars = 400;

    /// <summary>Forklaringen af, hvordan en server bruges, og noten, den giver.</summary>
    public sealed record Explanation(string Source, string Sentences)
    {
        /// <summary>Begyndelsen af noten. En teknisk note med samme begyndelse er brugerens forklaring for den samme server.</summary>
        public string Prefix => $"{Source}: brugerens forklaring: ";

        /// <summary>Noten, fx "Dexcom: brugerens forklaring: Du skal bruge Dexcom til at hente hendes målinger for de sidste 24 timer."</summary>
        public string Text => Prefix + Sentences;
    }

    /// <summary>
    /// Forklaringen i text, eller null. functions er de funktioner, brugeren har, med MCP-serverens navn (null for de indbyggede). Kun eksterne
    /// servere tæller, fordi det er dem, assistenten ikke kender på forhånd.
    /// </summary>
    public static Explanation? From(string? text, IReadOnlyList<(string Function, string? Source)> functions)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var external = functions.Where(x => !string.IsNullOrWhiteSpace(x.Source)).ToList();
        var sources = external.Select(x => x.Source!.Trim()).Distinct(StringComparer.Ordinal).ToList();
        if (sources.Count == 0)
        {
            return null;
        }

        string? source = null;
        var sentences = new List<string>();
        foreach (var sentence in Sentences(text))
        {
            var question = sentence.EndsWith('?');
            var named = NamedSource(sentence, sources, external);
            if (source is null)
            {
                if (named is not null && !question && HowTo().IsMatch(sentence))
                {
                    source = named;
                    sentences.Add(sentence);
                }

                continue;
            }

            // Efter forklaringen: trin (hent, find, regn …) og sætninger med samme slags ord om den samme server eller uden en server kommer med.
            if (question || (named is not null && named != source) || !(HowTo().IsMatch(sentence) || Steps().IsMatch(sentence)))
            {
                break;
            }

            sentences.Add(sentence);
        }

        return source is null ? null : new Explanation(source, Cut(string.Join(" ", sentences)));
    }

    /// <summary>Hvad der skal ske med forklaringen på en person med de tekniske noter notes: en ny note, en rettet note eller intet.</summary>
    public static (TechnicalIdNotes.Action Action, Guid? ReplaceId) Plan(Explanation explanation, IReadOnlyList<PersonFactDto> notes)
    {
        if (notes.Any(x => string.Equals(x.Text, explanation.Text, StringComparison.OrdinalIgnoreCase)))
        {
            return (TechnicalIdNotes.Action.Skip, null);
        }

        var same = notes.FirstOrDefault(x => x.Text.StartsWith(explanation.Prefix, StringComparison.OrdinalIgnoreCase));
        return same is null ? (TechnicalIdNotes.Action.Add, null) : (TechnicalIdNotes.Action.Replace, same.Id);
    }

    // MCP-serveren, sætningen nævner som et helt ord, ellers serveren for en funktion, den nævner ved navn.
    private static string? NamedSource(string sentence, List<string> sources, List<(string Function, string? Source)> external)
    {
        foreach (var source in sources)
        {
            if (Regex.IsMatch(sentence, $@"(?<![\p{{L}}\p{{N}}_]){Regex.Escape(source)}(?![\p{{L}}\p{{N}}_])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            {
                return source;
            }
        }

        return external.FirstOrDefault(x => Regex.IsMatch(sentence, $@"(?<![\p{{L}}\p{{N}}_]){Regex.Escape(x.Function)}(?![\p{{L}}\p{{N}}_])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)).Source?.Trim();
    }

    // Sætningerne på én linje hver: delt efter . ! ? og linjeskift, med tegnet.
    private static IEnumerable<string> Sentences(string text)
    {
        var current = new StringBuilder();
        foreach (var c in text)
        {
            if (c is '\r' or '\n')
            {
                if (current.ToString().Trim() is { Length: > 0 } line)
                {
                    yield return Clean(line);
                }

                current.Clear();
                continue;
            }

            current.Append(c);
            if (c is '.' or '!' or '?')
            {
                if (current.ToString().Trim() is { Length: > 0 } sentence)
                {
                    yield return Clean(sentence);
                }

                current.Clear();
            }
        }

        if (current.ToString().Trim() is { Length: > 0 } last)
        {
            yield return Clean(last);
        }
    }

    private static string Clean(string sentence) => string.Join(' ', sentence.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string Cut(string text)
    {
        if (text.Length <= MaxChars)
        {
            return text;
        }

        var end = text.LastIndexOf(' ', MaxChars - 2);
        return text[..(end > 0 ? end : MaxChars - 2)].TrimEnd() + " …";
    }

    // Ord, der siger, hvordan noget gøres: brug, kald, via, ligger i, du skal, husk at, hentes …
    [GeneratedRegex(@"\b(brug|bruge|bruges|benyt|benytte|benyttes|kald|kalde|kaldes|via|gennem|funktionen|funktionerne|hentes|findes|først|derefter|bagefter)\b|\b(ligger|står)\s+(i|på|under)\b|\b(skal|kan|må)\s+du\b|\bdu\s+(skal|kan|må)\b|\bhusk\s+at\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HowTo();

    // Trin efter en forklaring: »Hent så målingerne for 24 timer.« Ikke nok alene, fordi »Hent Sofies blodsukker i Dexcom« er en opgave og ikke en forklaring.
    [GeneratedRegex(@"\b(hent|hente|find|finde|vælg|tag|regn|beregn|lav|send|slå)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Steps();
}
