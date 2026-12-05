using System.Text;

namespace api.Managers.Documents;

/// <summary>
/// Sammenligner et navn, som brugeren sagde det (ofte gennem talegenkendelsen), med navnet på et dokument (step 62). Ren hjælper uden I/O.
/// Navne sammenlignes uden forskel på store og små bogstaver, mellemrum, bindestreger, tegn og endelsen, så »rabarber tærte« og
/// »Rabarbertærte.md« er det samme navn (Compact). Ligner navnet kun, giver Score et tal fra 0 til 1 ud fra bogstavsekvenser (trigrammer),
/// ord, der står i det andet navn (også inde i sammensatte ord og bøjet: »planen« passer til »Projektplan«), og små stavefejl i ord på
/// mindst fem bogstaver. Tal skal passe præcist, så »Budget 2026« ikke regnes for »Budget 2027«.
/// </summary>
public static class DocumentNameMatcher
{
    /// <summary>Et navn med mindst denne score, der er klart bedre end det næste (SureGap), regnes som det, brugeren mente.</summary>
    public const double SureScore = 0.8;

    /// <summary>Så meget skal det bedste navn være bedre end det næste for at være sikkert.</summary>
    public const double SureGap = 0.15;

    /// <summary>Et navn med mindst denne score foreslås.</summary>
    public const double SimilarScore = 0.45;

    /// <summary>Så mange bogstaver skal de fundne ord have, før et navn i en besked gør den til en dokumentopgave (step 64), så »planen« ikke tæller.</summary>
    public const int MentionMinChars = 8;

    /// <summary>Så mange bogstaver skal de fundne ord have, når beskeden allerede er en dokumentopgave (step 64), så »Læs planen op« finder Plan.md.</summary>
    public const int MentionTaskMinChars = 4;

    // Småord og ord om dokumenter, som ikke siger noget om, hvilket dokument der menes.
    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "af", "for", "fra", "i", "med", "om", "og", "på", "til", "ved", "en", "et", "den", "det", "de", "der", "som",
        "min", "mit", "mine", "jeg", "mig", "har", "op", "højt",
        "dokument", "dokumentet", "dokumenter", "dokumenterne", "fil", "filen", "filer", "filerne", "md",
        "the", "a", "an", "of", "to", "my", "file", "document"
    };

    // Bøjningsendelser, der tages af, når et ord ikke står i navnet, som det er (»planen« → »plan«, »opskriften« → »opskrift«).
    private static readonly string[] Endings = ["ernes", "erne", "ene", "ens", "ets", "er", "en", "et", "e", "s"];

    /// <summary>Navnet uden endelse med små bogstaver og kun bogstaver og tal: »Rabarber-tærte.md« bliver »rabarbertærte«.</summary>
    public static string Compact(string name) => Key(WithoutExtension(name));

    /// <summary>Teksten med små bogstaver og kun bogstaver og tal, uden at fjerne en endelse (til mappenavne): »Kunde portal« bliver »kundeportal«.</summary>
    public static string Key(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var c in Fold(text))
        {
            if (char.IsLetterOrDigit(c))
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }

    /// <summary>
    /// Endelsen med punktum og små bogstaver, når navnet har en (højst fem bogstaver eller tal efter det sidste punktum og ikke kun tal), ellers
    /// null: »Plan.DOCX« giver ».docx«, »Version 2.0« og »Noter fra J.P. Morgan« giver null.
    /// </summary>
    public static string? ExtensionOf(string name)
    {
        var trimmed = name.Trim();
        var withoutExtension = WithoutExtension(trimmed);
        return withoutExtension.Length == trimmed.Length ? null : trimmed[withoutExtension.Length..].ToLowerInvariant();
    }

    /// <summary>Ordene i navnet med små bogstaver uden endelsen, fx »Budget 2027.md« → budget, 2027.</summary>
    public static List<string> Words(string name)
    {
        var words = new List<string>();
        var current = new StringBuilder();
        foreach (var c in Fold(WithoutExtension(name)))
        {
            if (char.IsLetterOrDigit(c))
            {
                current.Append(c);
            }
            else if (current.Length > 0)
            {
                words.Add(current.ToString());
                current.Clear();
            }
        }

        if (current.Length > 0)
        {
            words.Add(current.ToString());
        }

        return words;
    }

    /// <summary>
    /// Hvor godt det, brugeren sagde (query, et navn eller en sti), passer til dokumentet name i mappen folderPath: 1 for det samme navn
    /// (Compact), ellers et tal fra 0 til 1. Mapper i query trækker lidt ned, når de ikke passer til folderPath.
    /// </summary>
    public static double Score(string query, string name, string folderPath = "")
    {
        var segments = query.Split('/', '\\').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
        if (segments.Count == 0)
        {
            return 0;
        }

        var queryName = segments[^1];
        var queryFolders = segments.Take(segments.Count - 1).ToList();
        var nameScore = NameScore(queryName, name, folderPath);
        if (queryFolders.Count == 0 || nameScore == 0)
        {
            return Math.Round(nameScore, 3);
        }

        var folder = Compact(folderPath);
        var folderMatch = queryFolders.Average(x => Contains(folder, Compact(x)));
        return Math.Round(nameScore * (0.85 + 0.15 * folderMatch), 3);
    }

    private static double NameScore(string queryName, string name, string folderPath)
    {
        var query = Compact(queryName);
        var candidate = Compact(name);
        if (query.Length == 0 || candidate.Length == 0)
        {
            return 0;
        }

        if (query == candidate)
        {
            return 1;
        }

        var queryWords = Meaningful(Words(queryName));
        var candidateWords = Meaningful(Words(name));
        var folder = Compact(folderPath);

        // Hvor meget af det, brugeren sagde, står i navnet (eller i mappen), og hvor meget af navnet står i det, brugeren sagde.
        var queryCoverage = queryWords.Average(word => Math.Max(Contains(candidate, word), 0.7 * Contains(folder, word)));
        var candidateCoverage = candidateWords.Average(word => Contains(query, word));
        var score = Math.Max(Dice(query, candidate), 0.7 * queryCoverage + 0.3 * candidateCoverage);

        // Tal skal passe præcist: et andet år eller nummer er et andet dokument.
        var numbers = queryWords.Where(IsNumber).ToList();
        if (numbers.Count > 0)
        {
            var candidateNumbers = Words(name).Concat(Words(folderPath)).Where(IsNumber).ToHashSet();
            if (numbers.Any(x => !candidateNumbers.Contains(x)))
            {
                score *= 0.6;
            }
        }

        return Math.Clamp(score, 0, 0.99);
    }

    /// <summary>
    /// Står dokumentnavnet i teksten (step 64)? Navnets ord uden småord søges i teksten uden mellemrum, også bøjet og med stavefejl som i Score,
    /// så »rabarber terte« står der som »Rabarbertærte.md«. Giver andelen af navnets ord, der står i teksten (1, når hele navnet står der), når mindst
    /// to tredjedele står der, og de fundne ord har mindst minChars bogstaver tilsammen, ellers 0. Med minChars 8 nævner »Hvad er planen?« ikke
    /// Plan.md, men »Læs opskriften på rabarber tærte op« nævner Rabarbertærte.md. Tal skal passe præcist.
    /// </summary>
    public static double Mentioned(string text, string name, int minChars)
    {
        var key = Key(text);
        var compactName = Compact(name);
        if (key.Length == 0 || compactName.Length == 0)
        {
            return 0;
        }

        if (compactName.Length >= Math.Max(3, minChars) && key.Contains(compactName, StringComparison.Ordinal))
        {
            return 1;
        }

        var words = Words(name).Where(x => !StopWords.Contains(x) && (x.Length >= 3 || IsNumber(x))).Distinct().ToList();
        if (words.Count == 0)
        {
            return 0;
        }

        var found = 0.0;
        var chars = 0;
        foreach (var word in words)
        {
            var score = Contains(key, word);
            if (score > 0)
            {
                found += score;
                chars += word.Length;
            }
        }

        var share = found / words.Count;
        return share >= 2.0 / 3 - 0.001 && chars >= minChars ? Math.Round(share, 3) : 0;
    }

    /// <summary>Står ordet i teksten: 1 som det er eller uden bøjningsendelse, 0,8 med én stavefejl (to i lange ord), ellers 0.</summary>
    private static double Contains(string text, string word)
    {
        if (text.Length == 0 || word.Length == 0)
        {
            return 0;
        }

        if (IsNumber(word))
        {
            return Words(text).Count > 0 && ContainsNumber(text, word) ? 1 : 0;
        }

        if (word.Length < 3)
        {
            return 0;
        }

        if (text.Contains(word, StringComparison.Ordinal) || text.Contains(Stem(word), StringComparison.Ordinal))
        {
            return 1;
        }

        if (word.Length < 5)
        {
            return 0;
        }

        var allowed = word.Length >= 10 ? 2 : 1;
        return Math.Min(ApproximateDistance(text, word), ApproximateDistance(text, Stem(word))) <= allowed ? 0.8 : 0;
    }

    /// <summary>Står tallet i teksten som et helt tal (»2027« i »budget2027«, men ikke i »20271«)?</summary>
    private static bool ContainsNumber(string text, string number)
    {
        for (var index = text.IndexOf(number, StringComparison.Ordinal); index >= 0; index = text.IndexOf(number, index + 1, StringComparison.Ordinal))
        {
            var before = index == 0 || !char.IsDigit(text[index - 1]);
            var after = index + number.Length == text.Length || !char.IsDigit(text[index + number.Length]);
            if (before && after)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Ordet uden en bøjningsendelse, når der er mindst fire bogstaver tilbage.</summary>
    private static string Stem(string word)
    {
        foreach (var ending in Endings)
        {
            if (word.Length - ending.Length >= 4 && word.EndsWith(ending, StringComparison.Ordinal))
            {
                return word[..^ending.Length];
            }
        }

        return word;
    }

    /// <summary>Det mindste antal rettelser, der skal til, for at word står et sted i text (Sellers' algoritme).</summary>
    private static int ApproximateDistance(string text, string word)
    {
        var previous = new int[word.Length + 1];
        var current = new int[word.Length + 1];
        for (var i = 0; i <= word.Length; i++)
        {
            previous[i] = i;
        }

        var best = word.Length;
        foreach (var c in text)
        {
            current[0] = 0;
            for (var i = 1; i <= word.Length; i++)
            {
                var cost = word[i - 1] == c ? 0 : 1;
                current[i] = Math.Min(Math.Min(previous[i - 1] + cost, previous[i] + 1), current[i - 1] + 1);
            }

            best = Math.Min(best, current[word.Length]);
            (previous, current) = (current, previous);
        }

        return best;
    }

    /// <summary>Hvor mange bogstavsekvenser på tre tegn de to navne har til fælles (Dice-koefficienten).</summary>
    private static double Dice(string first, string second)
    {
        var a = Trigrams(first);
        var b = Trigrams(second);
        var common = 0;
        foreach (var (trigram, count) in a)
        {
            if (b.TryGetValue(trigram, out var other))
            {
                common += Math.Min(count, other);
            }
        }

        return 2.0 * common / (a.Values.Sum() + b.Values.Sum());
    }

    private static Dictionary<string, int> Trigrams(string text)
    {
        var padded = $" {text} ";
        var result = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i + 3 <= padded.Length; i++)
        {
            var trigram = padded.Substring(i, 3);
            result[trigram] = result.GetValueOrDefault(trigram) + 1;
        }

        return result;
    }

    /// <summary>Ordene uden småord. Er der kun småord, bruges de alle.</summary>
    private static List<string> Meaningful(List<string> words)
    {
        var meaningful = words.Where(x => !StopWords.Contains(x)).ToList();
        return meaningful.Count > 0 ? meaningful : words.Count > 0 ? words : [string.Empty];
    }

    private static bool IsNumber(string word) => word.Length > 0 && word.All(char.IsDigit);

    private static string WithoutExtension(string name)
    {
        var trimmed = name.Trim();
        var dot = trimmed.LastIndexOf('.');
        return dot > 0 && trimmed.Length - dot <= 6 && trimmed[(dot + 1)..].All(char.IsLetterOrDigit) && !trimmed[(dot + 1)..].All(char.IsDigit)
            ? trimmed[..dot]
            : trimmed;
    }

    /// <summary>Små bogstaver, og accenter, som talegenkendelsen kan sætte, fjernes. Æ, ø og å bevares.</summary>
    private static string Fold(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var c in text.ToLowerInvariant())
        {
            builder.Append(c switch
            {
                'é' or 'è' or 'ê' or 'ë' => 'e',
                'á' or 'à' or 'â' => 'a',
                'ó' or 'ò' or 'ô' => 'o',
                'ú' or 'ù' or 'û' or 'ü' => 'u',
                'í' or 'ì' or 'î' or 'ï' => 'i',
                'ö' => 'ø',
                'ä' => 'æ',
                _ => c
            });
        }

        return builder.ToString();
    }
}
