using System.Text;
using System.Text.RegularExpressions;

namespace api.Managers.Conversations;

/// <summary>
/// Finder forkortelser i en sætning og skriver dem ud (step 57). Bygges én gang ud fra en liste: den første forkortelse med samme
/// stavemåde vinder, så brugerens egne (step 58) lægges før de indbyggede. Den længste stavemåde prøves først ("f.eks." før "eks."), et
/// mellemrum efter et punktum inde i forkortelsen er tilladt ("f. eks."), og forkortelsen skal stå som et helt ord. Et stort
/// begyndelsesbogstav bevares ("Mvh" bliver "Med venlig hilsen"). Et punktum, der også slutter sætningen, bliver.
/// </summary>
public sealed class SpeechAbbreviationMatcher
{
    // Står før BuiltIn, fordi statiske felter sættes i den rækkefølge, de står i.
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);

    /// <summary>Den indbyggede liste.</summary>
    public static SpeechAbbreviationMatcher BuiltIn { get; } = new(SpeechAbbreviations.BuiltIn);

    private readonly Dictionary<string, SpeechAbbreviation> _caseSensitive = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SpeechAbbreviation> _ignoreCase = new(StringComparer.Ordinal);
    private readonly Regex? _regex;

    public SpeechAbbreviationMatcher(IEnumerable<SpeechAbbreviation> abbreviations)
    {
        var used = new List<SpeechAbbreviation>();
        foreach (var abbreviation in abbreviations)
        {
            var key = Key(abbreviation.Abbreviation);
            if (key.Length == 0 || !char.IsLetterOrDigit(key[0]) || string.IsNullOrWhiteSpace(abbreviation.Expansion))
            {
                continue;
            }

            var added = abbreviation.CaseSensitive
                ? _caseSensitive.TryAdd(key, abbreviation)
                : _ignoreCase.TryAdd(key.ToLowerInvariant(), abbreviation);
            if (added)
            {
                used.Add(abbreviation);
            }
        }

        if (used.Count > 0)
        {
            var alternatives = used
                .OrderByDescending(x => Key(x.Abbreviation).Length)
                .Select(Pattern)
                .Distinct(StringComparer.Ordinal);
            _regex = new Regex(@"(?<![\p{L}\p{N}])(?:" + string.Join('|', alternatives) + ")", RegexOptions.CultureInvariant, MatchTimeout);
        }
    }

    /// <summary>Sætningen med forkortelserne skrevet ud.</summary>
    public string Expand(string text)
    {
        if (_regex is null || string.IsNullOrEmpty(text))
        {
            return text;
        }

        return _regex.Replace(text, match =>
        {
            var key = Key(match.Value);
            if (!_caseSensitive.TryGetValue(key, out var abbreviation) && !_ignoreCase.TryGetValue(key.ToLowerInvariant(), out abbreviation))
            {
                return match.Value;
            }

            if (SpeechAbbreviations.PartnerForms.Contains(key.ToLowerInvariant()) &&
                SpeechAbbreviations.PartnerWords.Contains(PreviousWord(text, match.Index)))
            {
                return match.Value;
            }

            var expansion = abbreviation.Expansion.Trim();
            if (!abbreviation.CaseSensitive && char.IsUpper(match.Value[0]) && char.IsLower(expansion[0]))
            {
                expansion = char.ToUpperInvariant(expansion[0]) + expansion[1..];
            }

            var rest = text.AsSpan(match.Index + match.Length);
            var keepsStop = match.Value.EndsWith('.') && (IsEnd(rest) || abbreviation.EndsSentence && StartsSentence(rest));
            return keepsStop ? expansion + "." : expansion;
        });
    }

    /// <summary>Forkortelsen uden mellemrum: nøglen, den slås op på.</summary>
    public static string Key(string abbreviation)
    {
        var builder = new StringBuilder(abbreviation.Length);
        foreach (var c in abbreviation.Trim())
        {
            if (!char.IsWhiteSpace(c))
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }

    /// <summary>Mønsteret for én stavemåde: et mellemrum er tilladt efter et punktum inde i den, og den skal stå som et helt ord.</summary>
    private static string Pattern(SpeechAbbreviation abbreviation)
    {
        var key = Key(abbreviation.Abbreviation);
        var builder = new StringBuilder();
        for (var i = 0; i < key.Length; i++)
        {
            builder.Append(Regex.Escape(key[i].ToString()));
            if (key[i] == '.' && i < key.Length - 1)
            {
                builder.Append(@"\s?");
            }
        }

        // Efter et punktum må der komme et tal ("nr.5"), men ikke et bogstav ("dr.dk").
        builder.Append(key[^1] == '.' ? @"(?!\p{L})" : @"(?![\p{L}\p{N}])");
        return (abbreviation.CaseSensitive ? "(?-i:" : "(?i:") + builder + ")";
    }

    private static string PreviousWord(string text, int index)
    {
        var end = index;
        while (end > 0 && char.IsWhiteSpace(text[end - 1]))
        {
            end--;
        }

        var start = end;
        while (start > 0 && char.IsLetter(text[start - 1]))
        {
            start--;
        }

        return text[start..end].ToLowerInvariant();
    }

    /// <summary>Kun mellemrum og afsluttende anførselstegn og parenteser efter: sætningen slutter her.</summary>
    private static bool IsEnd(ReadOnlySpan<char> rest)
    {
        foreach (var c in rest)
        {
            if (!char.IsWhiteSpace(c) && c is not ('"' or '\'' or ')' or ']' or '»' or '”'))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Et mellemrum og et stort bogstav efter: en ny sætning begynder.</summary>
    private static bool StartsSentence(ReadOnlySpan<char> rest)
    {
        var trimmed = rest.TrimStart();
        return trimmed.Length < rest.Length && trimmed.Length > 0 && char.IsUpper(trimmed[0]);
    }
}
