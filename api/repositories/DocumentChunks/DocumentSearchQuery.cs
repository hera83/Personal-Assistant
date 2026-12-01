using System.Text.RegularExpressions;

namespace api.Repositories.DocumentChunks;

/// <summary>
/// Laver et FTS5-udtryk ud fra almindelig tekst: ordene uden danske fyldord, hver i anførselstegn og med OR imellem, så et afsnit
/// med blot nogle af ordene findes, og bm25 sorterer de bedste først. Ord på mindst 4 tegn matcher også bøjninger
/// ("kundeportal" finder "kundeportalen"). Brugerens tekst kan derfor aldrig blive til FTS5-syntaks. Har teksten både ord og tal, skal et
/// fund have mindst ét af ordene, så et tal alene ikke giver et fund ("Hvad er 12 gange 14?" finder ikke "12. december", step 25).
/// Tallene tæller stadig med i bm25. Ren hjælper.
/// </summary>
public static partial class DocumentSearchQuery
{
    public const int MaxTerms = 16;

    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "ad", "af", "alle", "alt", "anden", "at", "blev", "blive", "bliver", "da", "de", "dem", "den", "denne", "der", "deres", "det",
        "dette", "dig", "din", "dine", "disse", "dit", "dog", "du", "efter", "eller", "en", "end", "er", "et", "for", "fra", "få", "får",
        "ham", "han", "hans", "har", "havde", "have", "hende", "hendes", "her", "hos", "hun", "hvad", "hvem", "hvilke", "hvilken", "hvis",
        "hvor", "hvordan", "hvorfor", "hvornår", "i", "ikke", "ind", "jeg", "jer", "jo", "kan", "kunne", "man", "mange", "med", "meget",
        "men", "mig", "min", "mine", "mit", "mod", "må", "ned", "noget", "nogle", "nu", "når", "og", "også", "om", "op", "os", "over",
        "på", "sig", "sin", "sine", "sit", "skal", "skulle", "som", "sådan", "til", "ud", "under", "var", "vi", "vil", "ville", "vor",
        "være", "været", "a", "an", "and", "are", "for", "in", "is", "of", "on", "or", "the", "to", "what", "with"
    };

    /// <summary>FTS5-udtrykket, eller null, når teksten ikke har ord at søge på.</summary>
    public static string? Build(string? text)
    {
        var words = SearchWords(text);
        var terms = words.Select(Term).ToList();
        var letters = words.Where(x => !x.All(char.IsNumber)).Select(Term).ToList();
        if (terms.Count == 0)
        {
            return null;
        }

        var all = string.Join(" OR ", terms);
        return letters.Count == 0 || letters.Count == terms.Count ? all : $"({string.Join(" OR ", letters)}) AND ({all})";
    }

    private static string Term(string word) => word.Length >= 4 ? $"\"{word}\"*" : $"\"{word}\"";

    /// <summary>Ordene at søge på: små bogstaver, uden fyldord og ord på ét tegn, højst MaxTerms (også til søgning uden FTS5, fx møder).</summary>
    public static List<string> SearchWords(string? text) =>
        Words().Matches((text ?? string.Empty).ToLowerInvariant())
            .Select(x => x.Value)
            .Where(x => x.Length >= 2 && !StopWords.Contains(x))
            .Distinct()
            .Take(MaxTerms)
            .ToList();

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Words();
}
