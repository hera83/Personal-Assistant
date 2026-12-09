using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using api.Infrastructure.AiAdapters.Dtos;

namespace api.Managers.Conversations;

/// <summary>
/// Vælger de funktioner, modellen får med, når de ikke alle kan være i kontekstvinduet (step 84), og søger i resten for funktionen find_functions.
/// Med 64 funktioner fylder definitionerne ca. 13.400 tokens (step 82), så med et kontekstvindue på 16384 er der ikke plads til dem alle sammen
/// med systembeskeden, samtalen og funktionernes svar. Kan de alle være der, sendes de alle, så serveren kan genbruge prompten (step 24).
/// Ren hjælper uden afhængigheder.
/// </summary>
public static partial class ToolSelection
{
    /// <summary>Funktionen, modellen bruger til at finde en funktion, den ikke har fået med. Den findes kun i modelløkken og ikke under Funktioner.</summary>
    public const string FindFunctionsName = "find_functions";

    /// <summary>Navnet, kaldet har i chatten.</summary>
    public const string FindFunctionsDisplayName = "Find funktion";

    /// <summary>Så mange funktioner giver find_functions højst ad gangen.</summary>
    public const int MaxFound = 6;

    /// <summary>
    /// Den faste kerne: tid og dato (også omregning til og fra UTC, step 92: ordet UTC er under fire bogstaver og giver aldrig et ordtræf), lommeregneren, personregistret, hukommelsen og at finde og læse et dokument. De kommer med før resten, fordi
    /// mange opgaver begynder med dem, og fordi beskeden sjældent siger det med ord, der står i funktionernes beskrivelser.
    /// </summary>
    public static readonly IReadOnlyList<string> CoreFunctions =
    [
        "get_current_date_time", "get_date_info", "time_to_utc", "time_from_utc", "calculate", "find_people", "get_person", "add_person_fact", "save_technical_note",
        "remember", "create_reminder", "search_memory", "find_document", "read_file"
    ];

    /// <summary>En funktion, der kan vælges: navnet, beskrivelsen, MCP-serveren (null for de indbyggede), værktøjets navn og den skønnede størrelse.</summary>
    public sealed record Candidate(string Name, string Description, string? Source, string ToolDisplayName, int Tokens);

    /// <summary>
    /// Det, valget bygger på. Message er brugerens besked (ord, der passer til funktionerne). MentionText er beskeden og konteksten før den
    /// (personerne med deres tekniske noter, projektet og de tidligere kald), hvor en MCP-servers navn gør, at alle dens funktioner kommer med.
    /// </summary>
    public sealed record Hints(IReadOnlyCollection<string> TaskFunctions, IReadOnlyCollection<string> CalledBefore, string Message, string MentionText)
    {
        public static readonly Hints None = new([], [], string.Empty, string.Empty);
    }

    /// <summary>Valget: alle funktioner, eller navnene på de valgte i den faste rækkefølge, og hvor mange der kom med af hver grund (til loggen).</summary>
    public sealed record Result(bool All, IReadOnlyList<string> Names, int Task, int Earlier, int Servers, int Words, int Core, int Rest,
        IReadOnlyList<string> ServerNames);

    /// <summary>En funktion, find_functions fandt.</summary>
    public sealed record Found(Candidate Candidate, int Score);

    /// <summary>Den del af budgettet, der holdes fri til beskeden, konteksten, en del af historikken og funktionernes svar.</summary>
    public static int Reserve(int budget) => budget / 4;

    /// <summary>Det mindste, der altid skal være tilbage til arbejdet (svarene fra funktionerne), også når beskeden og konteksten er store.</summary>
    public static int MinWork(int budget) => budget / 10;

    /// <summary>
    /// Så mange tokens må funktionerne fylde. Normalt afhænger det kun af kontekstvinduet og systembeskeden, så opvarmningen og et svar vælger de
    /// samme funktioner. Er beskeden og konteksten (latestTokens) store, bliver der mindre til funktionerne.
    /// </summary>
    public static int ToolBudget(int budget, int systemTokens, int latestTokens) =>
        Math.Max(0, Math.Min(budget - systemTokens - Reserve(budget), budget - systemTokens - latestTokens - MinWork(budget)));

    /// <summary>
    /// Vælger funktionerne inden for budgettet. Kan alle være der, er de alle med i den faste rækkefølge. Ellers er der plads til find_functions
    /// (findTokens), og funktionerne vælges i denne rækkefølge, så længe de kan være der: opgavens funktioner, funktioner kaldt tidligere i samtalen,
    /// alle funktioner fra en MCP-server, hvis navn står i beskeden eller konteksten, funktioner med ord fra beskeden (bedst først), kernen og så
    /// resten i den faste rækkefølge.
    /// Rækkefølgen i listen er valgt, så serveren kan genbruge mest muligt af prompten (step 24): først de valgte, som også er med uden tegn fra
    /// beskeden (kernen og så resten, som opvarmningen sender dem), og så dem, beskeden har givet, i den faste rækkefølge.
    /// </summary>
    public static Result Select(IReadOnlyList<Candidate> candidates, Hints hints, int toolBudget, int findTokens)
    {
        if (candidates.Sum(x => x.Tokens) <= toolBudget)
        {
            return new Result(true, candidates.Select(x => x.Name).ToList(), 0, 0, 0, 0, 0, 0, []);
        }

        // Den faste rækkefølge uden tegn fra beskeden: kernen først og så resten, som de står.
        var order = candidates.Where(x => CoreFunctions.Contains(x.Name)).Concat(candidates.Where(x => !CoreFunctions.Contains(x.Name))).ToList();
        var standard = Fill(order, toolBudget - findTokens);

        var remaining = toolBudget - findTokens;
        var chosen = new HashSet<string>(StringComparer.Ordinal);
        int Add(IEnumerable<Candidate> group)
        {
            var added = 0;
            foreach (var candidate in group)
            {
                if (!chosen.Contains(candidate.Name) && candidate.Tokens <= remaining)
                {
                    chosen.Add(candidate.Name);
                    remaining -= candidate.Tokens;
                    added++;
                }
            }

            return added;
        }

        var task = Add(candidates.Where(x => hints.TaskFunctions.Contains(x.Name)));
        var earlier = Add(candidates.Where(x => hints.CalledBefore.Contains(x.Name)));
        var serverNames = MentionedServers(candidates, hints.MentionText);
        var servers = Add(candidates.Where(x => x.Source is not null && serverNames.Contains(x.Source)));
        var words = Words(hints.Message);
        var wordMatches = Add(candidates
            .Select((x, index) => (Candidate: x, Index: index, Score: Score(x, words)))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Index)
            .Select(x => x.Candidate));
        var core = Add(order.Where(x => CoreFunctions.Contains(x.Name)));
        var rest = Add(order);

        var names = order.Where(x => chosen.Contains(x.Name) && standard.Contains(x.Name))
            .Concat(candidates.Where(x => chosen.Contains(x.Name) && !standard.Contains(x.Name)))
            .Select(x => x.Name)
            .ToList();
        return new Result(false, names, task, earlier, servers, wordMatches, core, rest, serverNames.Order(StringComparer.Ordinal).ToList());
    }

    /// <summary>Navnene på de funktioner, der er plads til i rækkefølgen (en, der ikke kan være der, springes over, og de næste prøves).</summary>
    private static HashSet<string> Fill(IEnumerable<Candidate> order, int tokens)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var candidate in order)
        {
            if (candidate.Tokens <= tokens)
            {
                names.Add(candidate.Name);
                tokens -= candidate.Tokens;
            }
        }

        return names;
    }

    /// <summary>
    /// Definitionen af find_functions, som modellen får, når ikke alle funktioner er med. Skemaet er det samme hver gang, så serveren kan genbruge det.
    /// </summary>
    public static AiToolDefinitionDto FindFunctionsDefinition() => new()
    {
        Name = FindFunctionsName,
        Description = "Finder en funktion, du ikke har fået med, fordi der ikke er plads til dem alle. Skriv, hvad opgaven handler om, fx et emne, " +
                      "et ord fra opgaven (også på engelsk), en funktions navn eller navnet på en ekstern server. De funktioner, du finder, kan du kalde med det samme.",
        ParametersSchema = FindFunctionsSchema
    };

    private static readonly JsonElement FindFunctionsSchema = JsonDocument.Parse("""
        {"type":"object","properties":{"query":{"type":"string","description":"Det, opgaven handler om: et emne, et ord fra opgaven, en funktions navn eller navnet på en ekstern server."}},"required":["query"]}
        """).RootElement.Clone();

    /// <summary>
    /// Søger i funktionerne, modellen ikke har fået med, for find_functions: ord fra søgningen i funktionens navn, værktøjets navn og MCP-serveren
    /// tæller mest, ord i beskrivelsen mindre, og en MCP-servers navn i søgningen giver alle dens funktioner. Det præcise navn på en funktion går
    /// først. Højst max, bedst først.
    /// </summary>
    public static List<Found> Find(IReadOnlyList<Candidate> candidates, string query, int max = MaxFound)
    {
        var trimmed = query.Trim();
        var words = Words(trimmed);
        var servers = MentionedServers(candidates, trimmed);
        return candidates
            .Select((x, index) => (Candidate: x, Index: index,
                Score: (string.Equals(x.Name, trimmed, StringComparison.OrdinalIgnoreCase) ? 100 : 0) +
                       (x.Source is not null && servers.Contains(x.Source) ? 5 : 0) +
                       Score(x, words)))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Index)
            .Take(max)
            .Select(x => new Found(x.Candidate, x.Score))
            .ToList();
    }

    /// <summary>Den første sætning i en beskrivelse på højst maxChars tegn, til svaret fra find_functions.</summary>
    public static string Short(string description, int maxChars = 200)
    {
        var text = string.Join(' ', description.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var end = text.IndexOf(". ", StringComparison.Ordinal);
        if (end > 0 && end < maxChars)
        {
            return text[..(end + 1)];
        }

        return text.Length <= maxChars ? text : text[..maxChars].TrimEnd() + " …";
    }

    /// <summary>MCP-serverne, hvis navn står som et helt ord i teksten (uden forskel på store og små bogstaver), fx »Dexcom« i en teknisk note.</summary>
    public static HashSet<string> MentionedServers(IReadOnlyList<Candidate> candidates, string text)
    {
        var found = new HashSet<string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(text))
        {
            return found;
        }

        foreach (var source in candidates.Select(x => x.Source).OfType<string>().Distinct())
        {
            if (!string.IsNullOrWhiteSpace(source) &&
                Regex.IsMatch(text, $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(source.Trim())}(?![\p{{L}}\p{{N}}])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            {
                found.Add(source);
            }
        }

        return found;
    }

    /// <summary>
    /// Hvor godt en funktion passer til ordene: 3 for hvert ord, der står i funktionens navn, værktøjets navn eller MCP-serverens navn, ellers 1, når det
    /// står i beskrivelsen. Ord passer, når de første 4-5 bogstaver er ens (»mails« og »mail«, »påmindelse« og »påmindelser«).
    /// </summary>
    public static int Score(Candidate candidate, IReadOnlyList<string> words)
    {
        if (words.Count == 0)
        {
            return 0;
        }

        var names = Words(candidate.Name + " " + candidate.ToolDisplayName + " " + candidate.Source, filterStopWords: false);
        var description = Words(candidate.Description, filterStopWords: false);
        var score = 0;
        foreach (var word in words)
        {
            if (names.Any(x => Same(x, word)))
            {
                score += 3;
            }
            else if (description.Any(x => Same(x, word)))
            {
                score += 1;
            }
        }

        return score;
    }

    /// <summary>
    /// Ordene i en tekst med små bogstaver, uden dubletter: delt ved alt andet end bogstaver og cifre og ved et stort bogstav efter et lille
    /// (getGlucose), mindst 4 tegn og uden almindelige småord.
    /// </summary>
    public static List<string> Words(string? text, bool filterStopWords = true)
    {
        var words = new List<string>();
        if (string.IsNullOrEmpty(text))
        {
            return words;
        }

        var current = new StringBuilder();
        void Flush()
        {
            if (current.Length >= 4)
            {
                var word = current.ToString().ToLowerInvariant();
                if ((!filterStopWords || !StopWords.Contains(word)) && !words.Contains(word))
                {
                    words.Add(word);
                }
            }

            current.Clear();
        }

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (!char.IsLetterOrDigit(c))
            {
                Flush();
                continue;
            }

            if (char.IsUpper(c) && i > 0 && char.IsLower(text[i - 1]))
            {
                Flush();
            }

            current.Append(c);
        }

        Flush();
        return words;
    }

    /// <summary>To ord er det samme, når de første 4-5 bogstaver er ens (det korteste ord har mindst 4).</summary>
    private static bool Same(string a, string b)
    {
        var length = Math.Min(5, Math.Min(a.Length, b.Length));
        return length >= 4 && a.AsSpan(0, length).SequenceEqual(b.AsSpan(0, length));
    }

    /// <summary>Småord og ord, der står i næsten enhver besked, og som derfor ikke siger, hvilken funktion der skal bruges.</summary>
    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "alle", "alt", "andre", "andet", "bare", "blev", "blive", "bliver", "både", "denne", "deres", "dette", "disse", "efter", "eller", "fordi",
        "først", "gerne", "godt", "have", "havde", "hele", "helt", "hende", "hendes", "hans", "hvad", "hvem", "hvilke", "hvilken", "hvis", "hvor",
        "hvordan", "hvornår", "hvorfor", "ikke", "ingen", "inden", "igen", "jeres", "kunne", "lidt", "lige", "mange", "meget", "mere", "mest",
        "mine", "dine", "sine", "vores", "noget", "nogle", "også", "over", "sådan", "skal", "skulle", "selv", "siden", "sige", "under", "uden",
        "ville", "være", "været", "gøre", "altså", "okay", "venligst", "please", "give", "finde", "hent", "hente", "vise", "fortæl", "fortælle",
        "spørg", "hjælp", "hjælpe", "bruge", "prøv", "prøve", "måske", "kommer", "komme", "lave", "laver", "find", "show", "tell", "with", "from",
        "that", "this", "what", "have", "will", "your", "about", "tak", "måde", "brug", "gang", "gange", "også", "sige", "siger", "dig", "mig"
    };
}
