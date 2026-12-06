using System.Text.RegularExpressions;
using api.Managers.Documents;

namespace api.Managers.Conversations;

/// <summary>
/// Beder beskeden om at arbejde på et projekt (step 68)? Fx "Hej, jeg ønsker at arbejde på projektet Vagtplanlægning", "Åbn projektet Kundeportal",
/// "Fortsæt med projektet …", "Skift til projektet …" og "Lad os snakke om projektet …". Kun med ordet projekt foran navnet: "Lad os snakke om
/// Vagtplanlægning" kan lige så godt være et dokument. Ordgrænser, så "projektplan" og "projekter" ikke tæller. Ren hjælper.
/// </summary>
public static partial class ProjectRequest
{
    /// <summary>Så mange ord efter "projektet" bruges højst som navnet.</summary>
    public const int MaxNameWords = 8;

    private static readonly HashSet<string> TrailingWords =
    [
        "i", "dag", "idag", "igen", "nu", "lige", "tak", "please", "så", "for", "mig", "os", "her", "med", "dig", "videre", "lidt", "sammen",
        "ok", "okay", "først", "venligst"
    ];

    /// <summary>
    /// Navnet på projektet, som beskeden beder om at arbejde på, med op til MaxNameWords ord (resten af sætningen kan komme med, fx "Kundeportal og
    /// fortæl mig status", så opslaget prøver også begyndelsen af navnet, ProjectNames). Null, når beskeden ikke beder om et projekt.
    /// </summary>
    public static string? Name(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var match = Request().Match(text);
        if (!match.Success)
        {
            return null;
        }

        var words = match.Groups["name"].Value
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim('"', '\'', '»', '«', '“', '”', '„', ',', ';', ':'))
            .Where(x => x.Length > 0)
            .Take(MaxNameWords)
            .ToList();

        // Fyldord til sidst: "projektet Kundeportal i dag", "projektet Vagtplanlægning igen tak".
        while (words.Count > 1 && TrailingWords.Contains(words[^1].ToLowerInvariant()))
        {
            words.RemoveAt(words.Count - 1);
        }

        var name = string.Join(' ', words);
        return name.Length == 0 || TrailingWords.Contains(name.ToLowerInvariant()) ? null : name;
    }

    /// <summary>Det korte navn til en besked: navnet til det første komma eller "og", fx "Kundeportal" for "Kundeportal og fortæl mig status".</summary>
    public static string ShortName(string name)
    {
        var cut = ShortCut().Match(name);
        return cut.Success && cut.Index > 0 ? name[..cut.Index].Trim() : name.Trim();
    }

    /// <summary>Assistentens svar, når intet projekt hedder eller ligner navnet, og funktionen Opret projekt er med. CreateQuestionName læser det igen.</summary>
    public static string CreateQuestion(string name) => $"Du har intet projekt, der hedder »{name}«. Skal jeg oprette det?";

    /// <summary>Navnet, når assistentens forrige svar var spørgsmålet fra CreateQuestion, ellers null.</summary>
    public static string? CreateQuestionName(string? previousAssistantText) =>
        previousAssistantText is not null && CreateAsked().Match(previousAssistantText.Trim()) is { Success: true } match ? match.Groups["name"].Value : null;

    /// <summary>
    /// Navnene i spørgsmålet "Mente du projektet »A« eller »B«?" (ProjectNames.Question), når det var assistentens forrige svar, ellers en tom liste.
    /// </summary>
    public static List<string> SuggestedNames(string? previousAssistantText) =>
        previousAssistantText is not null && previousAssistantText.TrimStart().StartsWith("Mente du projektet ", StringComparison.Ordinal)
            ? [.. Quoted().Matches(previousAssistantText).Select(x => x.Groups["name"].Value)]
            : [];

    /// <summary>
    /// Hvilket af navnene brugerens svar vælger: "ja" ved ét navn, "den første", "nummer 2" eller "den sidste", eller navnet (også delt, bøjet og med
    /// stavefejl, DocumentNameMatcher.Mentioned). Null, når svaret ikke vælger ét.
    /// </summary>
    public static string? Choice(string text, IReadOnlyList<string> names)
    {
        if (names.Count == 0 || string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var answer = SpeechConfirmation.Parse(text);
        if (answer == false)
        {
            return null;
        }

        var scored = names
            .Select(name => (Name: name, Score: DocumentNameMatcher.Mentioned(text, name, DocumentNameMatcher.MentionTaskMinChars)))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Name.Length)
            .ToList();
        if (scored.Count > 0 && (scored.Count == 1 || scored[0].Score > scored[1].Score || scored[0].Name.Length > scored[1].Name.Length))
        {
            return scored[0].Name;
        }

        // Et ord, der kun står i ét af navnene, fx "Den til vinter" for »Vagtplan for vinter«, når det andet er »Vagtplan for sommer«.
        var said = Word().Matches(text).Select(x => x.Value.ToLowerInvariant()).ToList();
        var words = names.Select(name => Word().Matches(name).Select(x => x.Value.ToLowerInvariant()).ToHashSet()).ToList();
        var distinct = names
            .Where((_, index) => words[index]
                .Where(word => word.Length >= 3 && words.Where((_, other) => other != index).All(others => !others.Contains(word)))
                .Any(word => said.Any(x => x.StartsWith(word, StringComparison.Ordinal))))
            .ToList();
        if (distinct.Count == 1)
        {
            return distinct[0];
        }

        if (Ordinal().Match(text) is { Success: true } ordinal)
        {
            var index = ordinal.Groups["word"].Value.ToLowerInvariant() switch
            {
                "første" or "1" => 0,
                "anden" or "andet" or "2" => 1,
                "tredje" or "3" => 2,
                "sidste" => names.Count - 1,
                _ => -1
            };
            return index >= 0 && index < names.Count ? names[index] : null;
        }

        return answer == true && names.Count == 1 ? names[0] : null;
    }

    [GeneratedRegex(@"^Du har intet projekt, der hedder »(?<name>[^«»]+)«\. Skal jeg oprette det\?$")]
    private static partial Regex CreateAsked();

    [GeneratedRegex(@"»(?<name>[^«»]+)«")]
    private static partial Regex Quoted();

    [GeneratedRegex(@"\p{L}+|\d+")]
    private static partial Regex Word();

    [GeneratedRegex(@"\b(?:den|det|nummer|nr\.?)\s+(?<word>første|anden|andet|tredje|sidste|[123])\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Ordinal();

    // Udsagnsordet, evt. "det/mit/vores/vort", "projekt" eller "projektet" (aldrig "projektplan" eller "projekter"), evt. "der/som hedder" eller
    // "kaldet", og navnet til sætningens slutning.
    [GeneratedRegex(
        @"\b(?:arbejde(?:r)?\s+(?:videre\s+)?(?:på|med)|arbejd\s+(?:videre\s+)?(?:på|med)|åbne?|åbner|fortsætte?(?:\s+med)?|fortsæt(?:\s+med)?|" +
        @"gå\s+videre\s+med|skifte?\s+til|skift\s+til|snakke?\s+(?:lidt\s+)?om|tale\s+(?:lidt\s+)?om|tage?\s+fat\s+på|se\s+på|kigge?\s+på|" +
        @"komme?\s+videre\s+med|starte?\s+på|genoptage?)\s+" +
        @"(?:(?:det|mit|vores|vort)\s+)?projekt(?:et)?\b(?!\s*(?:plan|planen|beskrivelse|beskrivelsen)\b)" +
        @"(?:\s*,?\s*(?:der|som)\s+hedder|\s+kaldet|\s+med\s+navnet|\s+om)?\s+(?<name>[^.!?\n]+)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Request();

    [GeneratedRegex(@"\s*(?:,|;|\s-\s|\bog\b|\bsamt\b|\bså\b)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ShortCut();
}
