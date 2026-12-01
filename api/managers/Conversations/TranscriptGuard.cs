using System.Text.RegularExpressions;

namespace api.Managers.Conversations;

/// <summary>Hvorfor en transskription ikke bliver en besked.</summary>
public enum TranscriptVerdict
{
    Ok,

    /// <summary>Teksten er på fransk, tysk eller engelsk. Brugeren taler dansk, så det er modellen, der har fundet på noget.</summary>
    NotDanish,

    /// <summary>Teksten gentager det samme igen og igen (en model, der kører i ring).</summary>
    Repeats,

    /// <summary>Tekstning og tak for at se med, som talemodeller finder på til lyd uden tale.</summary>
    Credit
}

/// <summary>
/// Kontrol af teksten fra tale ind (ren hjælper, step 27). En model, der skal skrive noget, finder på tekst til støj, ekko og meget
/// kort lyd: sætninger på fransk eller tysk, den samme sætning gentaget og tekstning fra film. Her bliver det til ingen besked
/// i stedet for en besked fra brugeren. Reglerne er snævre, så brugerens egne sætninger bliver (et enkelt lånt ord er stadig dansk).
/// </summary>
public static partial class TranscriptGuard
{
    public static TranscriptVerdict Check(string text)
    {
        if (Credit().IsMatch(text.ToLowerInvariant()))
        {
            return TranscriptVerdict.Credit;
        }

        var words = SpeechEcho.Words(text);
        if (Repeats(words))
        {
            return TranscriptVerdict.Repeats;
        }

        var danish = words.Count(Danish.Contains);
        var french = words.Count(French.Contains);
        var german = words.Count(German.Contains);
        var english = words.Count(English.Contains);
        var foreign = Math.Max(french, Math.Max(german, english));

        // To eller flere ord fra et andet sprog og flere end de danske. En kort ytring uden danske ord, på fransk eller tysk, er også fremmed.
        if ((foreign >= 2 && foreign > danish) || (words.Count <= 3 && danish == 0 && Math.Max(french, german) >= 1))
        {
            return TranscriptVerdict.NotDanish;
        }

        return TranscriptVerdict.Ok;
    }

    /// <summary>Det samme ord mindst 5 gange i træk, eller en gruppe på 2-4 ord mindst 3 gange i træk, eller meget få forskellige ord i en lang tekst.</summary>
    private static bool Repeats(List<string> words)
    {
        for (var size = 1; size <= 4; size++)
        {
            var needed = size == 1 ? 5 : 3;
            for (var start = 0; start + size * needed <= words.Count; start++)
            {
                var repeats = 1;
                while (start + size * (repeats + 1) <= words.Count && SameGroup(words, start, start + size * repeats, size))
                {
                    repeats++;
                }

                if (repeats >= needed)
                {
                    return true;
                }
            }
        }

        return words.Count >= 12 && words.Distinct().Count() < words.Count * 0.3;
    }

    private static bool SameGroup(List<string> words, int first, int second, int size)
    {
        for (var i = 0; i < size; i++)
        {
            if (words[first + i] != words[second + i])
            {
                return false;
            }
        }

        return true;
    }

    // Småord, der ikke også er danske ord. Fx er "du", "de", "den", "mit" og "man" udeladt, fordi de findes på dansk.
    private static readonly HashSet<string> Danish = new(StringComparer.Ordinal)
    {
        "og", "er", "det", "at", "en", "et", "til", "på", "med", "ikke", "jeg", "du", "har", "kan", "hvad", "der", "den", "de", "for",
        "om", "som", "så", "fra", "vil", "var", "være", "nu", "mig", "dig", "min", "din", "vi", "os", "jo", "men", "eller", "hvis",
        "når", "hvor", "hvordan", "hvem", "også", "meget", "skal", "godt", "ja", "nej", "hej", "tak", "ind", "ud", "op", "ned", "her",
        "bare", "lige", "nogle", "nogen", "noget", "alle", "mere", "bliver", "blev", "kunne", "ville", "skulle", "sig", "sin", "sit",
        "havde", "mit", "vores", "jeres", "deres", "dem", "ham", "hende", "af", "efter", "over", "under", "uden", "mod", "igen",
        "endnu", "altså", "lidt", "rigtig", "rigtigt", "måske", "gerne", "fordi", "hvorfor", "hvornår", "ikke", "dag", "tid"
    };

    private static readonly HashSet<string> French = new(StringComparer.Ordinal)
    {
        "le", "la", "les", "des", "est", "une", "pas", "vous", "nous", "je", "tu", "il", "elle", "ce", "que", "qui", "pour",
        "avec", "mais", "bonjour", "merci", "oui", "très", "comment", "être", "avoir", "ça", "au", "aux", "ne", "sont",
        "suis", "êtes", "ils", "elles", "cette", "ces", "aussi", "bien", "tout", "fait", "faire", "peut", "comme", "où", "quoi"
    };

    private static readonly HashSet<string> German = new(StringComparer.Ordinal)
    {
        "die", "das", "und", "ist", "nicht", "ich", "sie", "wir", "ein", "eine", "einen", "für", "auf", "auch", "wie", "danke",
        "bitte", "nein", "sind", "haben", "werden", "aber", "oder", "von", "zu", "im", "aus", "bei", "nach", "dass", "wird",
        "kann", "können", "wenn", "noch", "nur", "sehr", "schon", "guten", "was", "wer", "hier", "diese", "ihr", "ihre",
        "mein", "dein", "uns", "euch", "dann", "denn", "weil", "gut"
    };

    private static readonly HashSet<string> English = new(StringComparer.Ordinal)
    {
        "the", "and", "are", "you", "this", "that", "with", "have", "what", "can", "please", "hello", "thank", "thanks", "your",
        "from", "will", "would", "there", "about", "which", "how", "do", "does", "of", "it", "my", "we", "they", "were", "been",
        "like", "good", "yes", "in", "on", "be", "was", "not", "so", "if"
    };

    // Tekstning og tak, som talemodeller skriver til lyd uden tale.
    [GeneratedRegex(@"undertekster af|tekstet af|tekster af|tak fordi du (så|kiggede|lyttede)|tak for (at se|at have set|at lytte)|subtitles? by|subtitled by|amara\.org|thanks for watching|untertitel")]
    private static partial Regex Credit();
}
