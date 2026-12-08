using System.Text.RegularExpressions;
using api.Data.Models;
using api.Extensions;
using api.Managers.People.Dtos;
using api.Repositories.People.Dtos;

namespace api.Managers.People;

/// <summary>
/// Finder de personer i personregistret, en besked handler om (step 75), så samtalen kun tager dem med før beskeden og ikke hele registret:
/// <list type="bullet">
/// <item>navne og kaldenavne, også i ejefald ("Sofies") og fornavnet alene. Navne på højst tre bogstaver skal stå med stort.</item>
/// <item>relationsord efter min, mit, mine eller vores med højst to ord imellem ("min datter", "vores to børn", "min kones"), og "børnene",
/// "ungerne" og "familien" uden. Et kønnet ord ("datter") giver personer med det køn, ellers dem uden køn.</item>
/// <item>brugeren selv ("om mig", "hvem er jeg", "min alder", brugerens navn) giver AboutSelf.</item>
/// <item>ord fra oplysningerne ("Hvem går til fodbold?"): ord på mindst fem bogstaver, der ikke er fyldord, med samme begyndelse som et ord i en
/// oplysning. Et ord, der passer til flere end seks personer, siger ikke noget og bruges ikke.</item>
/// <item>siger beskeden kun "hun", "han" eller "de" (eller begynder den med "og"), og nævner den ingen, bruges personerne fra brugerens forrige
/// besked (FollowUp). Til konteksten (Find, ikke Named) gælder det også en kort besked med "det" eller "den" (step 86: »Hvordan har det været
/// det sidste døgn?« efter »Hvad er min datters blodsukker?«).</item>
/// <item>oplysninger, hvis embedding ligner beskeden (step 76): deres personer lægges sammen med dem fra ordene i oplysningerne med Reciprocal
/// Rank Fusion, efter dem, beskeden nævner ved navn eller relation. En oplysning om brugeren selv giver AboutSelf. De afgør aldrig, om beskeden
/// følger op på den forrige, og i en opfølgning kommer der ingen nye personer med.</item>
/// </list>
/// Ren hjælper uden afhængigheder.
/// </summary>
public static partial class PersonMentions
{
    /// <summary>Højst så mange personer pr. besked.</summary>
    public const int MaxPeople = 6;

    /// <summary>Ord fra oplysningerne skal have mindst så mange tegn.</summary>
    public const int MinFactWordLength = 5;

    /// <summary>Et ord, der står i oplysningerne om flere personer end det, bruges ikke.</summary>
    public const int MaxPeoplePerFactWord = 6;

    // Højst to ord mellem min og relationsordet: "min ældste datter", "min kone og børn".
    private const int MaxWordsBetween = 2;

    private static readonly HashSet<string> Possessives = ["min", "mit", "mine", "vores"];

    // Andres: "min datter og hendes veninde" er ikke brugerens veninde.
    private static readonly HashSet<string> OtherPossessives =
        ["din", "dit", "dine", "jeres", "hans", "hendes", "dens", "dets", "deres", "sin", "sit", "sine"];

    private static readonly HashSet<string> BackReferences = ["hun", "hende", "hendes", "han", "ham", "hans", "de", "dem", "deres", "begge", "vedkommende"];

    // Ord på mindst fem bogstaver, der står i mange beskeder og ikke siger noget om en person.
    private static readonly HashSet<string> StopWords =
    [
        "hvordan", "hvornår", "hvilken", "hvilket", "hvilke", "hvorfor", "hvorhenne", "hvorvidt", "noget", "nogen", "nogle", "andre", "anden",
        "andet", "eller", "efter", "under", "mellem", "meget", "mange", "altid", "aldrig", "gerne", "kunne", "skulle", "ville", "havde",
        "bliver", "blive", "blevet", "været", "siger", "sagde", "synes", "tænker", "fortæl", "fortælle", "hjælp", "hjælpe", "venligst",
        "dette", "disse", "denne", "ingen", "inden", "igennem", "omkring", "sammen", "stadig", "allerede", "måske", "rigtig", "faktisk",
        "ellers", "derfor", "fordi", "selvom", "gammel", "gamle", "ældre", "ældst", "ældste", "yngre", "yngste", "alder", "fødselsdag",
        "person", "personen", "personer", "personerne", "oplysning", "oplysninger", "oplysningerne", "register", "registret",
        "personregistret", "huske", "husker", "kender", "kende", "hedder", "hedde", "navnet", "navne", "lige", "også", "samme",
        "første", "sidste", "næste", "seneste", "dagen", "dage", "uger", "måned", "måneder", "timer", "minutter", "hvert", "hver",
        "alle", "allesammen", "tilbage", "frem", "videre", "senere", "tidligere", "lidt", "virkelig", "egentlig", "kommer", "komme",
        "gøre", "gjorde", "giver", "give", "tager", "tage", "finde", "finder", "skriv", "skrive", "svare", "svar", "spørg", "spørge",
        "tjek", "tjekke", "sende", "sendt", "læse", "læser", "status", "situation", "information", "informationer"
    ];

    // Brugeren selv: "Hvem er jeg?", "Fortæl om mig", "Hvad ved du om mig selv?".
    [GeneratedRegex(@"\b(mig selv|om mig|hvem er jeg|hvad hedder jeg|mit navn|hvor gammel er jeg|min alder|min fødselsdag|mine oplysninger)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SelfPattern();

    [GeneratedRegex(@"[\p{L}\p{N}]+(?:-[\p{L}\p{N}]+)*")]
    private static partial Regex WordPattern();

    /// <summary>
    /// De personer, text handler om. previousText er brugerens forrige besked i samtalen, til "hun", "han" og "de". similarFactIds er de
    /// oplysninger, hvis embedding ligner beskeden, bedst først (step 76). Uden dem (ingen rolle Embeddings, tale og møder) findes personerne
    /// kun ud fra ordene.
    /// </summary>
    public static PersonMentionsDto Find(PersonRegisterDto register, string? text, string? previousText = null,
        IReadOnlyList<Guid>? similarFactIds = null)
    {
        var current = FindIn(register, text);
        var result = current.Result;

        // Opfølgningen afgøres kun ud fra ordene, så en oplysning, der ligner "Og hvad med hende?", ikke tager personen fra den forrige besked.
        if (result.PersonIds.Count == 0 && !result.AboutSelf && !string.IsNullOrWhiteSpace(previousText) && (RefersBack(text) || RefersBackToThing(text)))
        {
            var previous = FindIn(register, previousText).Result;
            if (previous.PersonIds.Count > 0 || previous.AboutSelf)
            {
                result.PersonIds = previous.PersonIds;
                result.AboutSelf = previous.AboutSelf;
                result.FollowUp = true;
                result.SimilarFactIds = SimilarFactsOf(register, similarFactIds, result);
                return result;
            }
        }

        if (similarFactIds is { Count: > 0 })
        {
            AddSimilar(register, current, similarFactIds);
        }

        return result;
    }

    /// <summary>
    /// De personer, text nævner direkte (step 79): navne, kaldenavne og relationsord, og brugeren selv ved navn eller som "om mig", "mine
    /// oplysninger" osv. Ikke ord fra oplysningerne og ikke oplysninger, der ligner. Siger beskeden kun "hun", "han" eller "de", bruges dem, brugerens
    /// forrige besked nævnte direkte (FollowUp). Samtalen bruger det til at afgøre, om en besked om at gemme handler om en person, og hvilken
    /// person et id hører til, så en oplysning aldrig havner på en person, beskeden kun ligner.
    /// </summary>
    public static PersonMentionsDto Named(PersonRegisterDto register, string? text, string? previousText = null)
    {
        var current = FindIn(register, text);
        if (current.Direct.Count > 0 || current.NamedSelf)
        {
            return new PersonMentionsDto { PersonIds = current.Direct.Take(MaxPeople).ToList(), AboutSelf = current.NamedSelf };
        }

        if (!string.IsNullOrWhiteSpace(previousText) && RefersBack(text))
        {
            var previous = FindIn(register, previousText);
            if (previous.Direct.Count > 0 || previous.NamedSelf)
            {
                return new PersonMentionsDto
                {
                    PersonIds = previous.Direct.Take(MaxPeople).ToList(),
                    AboutSelf = previous.NamedSelf,
                    FollowUp = true
                };
            }
        }

        return new PersonMentionsDto();
    }

    /// <summary>
    /// Om text har et relationsord for en af brugerens egne ("min datter", "min kones", "børnene"), også når registret ikke har personen endnu (step 79),
    /// så en besked om at gemme på personen ikke bliver et dokument, og modellen kan oprette personen.
    /// </summary>
    public static bool HasRelationWord(string? text)
    {
        var tokens = Words(text);
        for (var i = 0; i < tokens.Count; i++)
        {
            if (PersonRelationWords.GetWithGenitive(tokens[i].Lower, out _) is { } word && (word.WithoutPossessive || HasPossessive(tokens, i)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Om text nævner noget, brugeren selv har ("mit blodsukker", "min sensor"): "min", "mit" eller "mine" uden et relationsord eller en af brugerens
    /// egne betegnelser lige efter ("min datter" og "min nabo" tæller ikke). Bruges af de automatiske tekniske noter (step 79): nævner beskeden både en
    /// person og noget af brugerens eget ("send Sofie mit blodsukker"), ved samtalen ikke, hvis id'et er, og gemmer intet.
    /// </summary>
    public static bool MentionsOwnThing(PersonRegisterDto register, string? text)
    {
        var tokens = Words(text);
        var labels = RelationsToSelf(register)
            .Where(x => x.Type == PersonRelationType.Other && x.Word.Length > 0)
            .Select(x => Words(x.Word).Select(w => w.Lower).ToArray())
            .Where(x => x.Length > 0)
            .ToList();

        for (var i = 0; i < tokens.Count - 1; i++)
        {
            if (tokens[i].Lower is not ("min" or "mit" or "mine"))
            {
                continue;
            }

            var relation = false;
            for (var j = i + 1; j < tokens.Count && j <= i + 1 + MaxWordsBetween && !relation; j++)
            {
                relation = PersonRelationWords.GetWithGenitive(tokens[j].Lower, out _) is not null ||
                           labels.Any(key => MatchesAt(tokens, j, key, requireCapital: false));
            }

            if (!relation)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Relationerne til brugeren set fra brugeren: hvad hver person er for brugeren ("datter"). Tom uden en person med Det er mig.</summary>
    public static List<PersonRelationViewDto> RelationsToSelf(PersonRegisterDto register)
    {
        var self = register.People.FirstOrDefault(x => x.IsSelf);
        if (self is null)
        {
            return [];
        }

        var byId = register.People.ToDictionary(x => x.Id);
        return register.Relations
            .Where(x => x.PersonId == self.Id || x.RelatedPersonId == self.Id)
            .Select(x => PersonTexts.View(x, self.Id, byId))
            .Where(x => byId.ContainsKey(x.OtherPersonId))
            .ToList();
    }

    /// <summary>Ordene i en tekst med små bogstaver, også dele af ord med bindestreg ("fodbold-træning" giver "fodbold" og "træning").</summary>
    public static List<string> ContentWords(string? text) =>
        Words(text).SelectMany(x => x.Lower.Split('-')).Where(IsContentWord).Distinct().ToList();

    /// <summary>To ord er det samme, når de er ens, eller når det korteste (mindst fem tegn) er begyndelsen af det længste.</summary>
    public static bool SameWord(string a, string b)
    {
        if (a == b)
        {
            return true;
        }

        var (shorter, longer) = a.Length <= b.Length ? (a, b) : (b, a);
        return shorter.Length >= MinFactWordLength && longer.StartsWith(shorter, StringComparison.Ordinal);
    }

    // Personerne fra oplysninger, der ligner beskeden, lagt sammen med dem fra ordene i oplysningerne (begge bedst først), efter dem, beskeden nævner.
    private static void AddSimilar(PersonRegisterDto register, Found current, IReadOnlyList<Guid> similarFactIds)
    {
        var result = current.Result;
        var people = register.People.ToDictionary(x => x.Id);
        var owners = register.Facts.ToDictionary(x => x.Id, x => x.PersonId);
        var similar = new List<Guid>();
        foreach (var factId in similarFactIds)
        {
            if (!owners.TryGetValue(factId, out var personId) || !people.TryGetValue(personId, out var person))
            {
                continue;
            }

            if (person.IsSelf)
            {
                result.AboutSelf = true;
            }
            else if (!current.Direct.Contains(personId) && !similar.Contains(personId))
            {
                similar.Add(personId);
            }
        }

        // OrderByDescending er stabil, så ved samme score går personen fra ordene først.
        var fused = VectorMath.Fuse<Guid>(current.FromFacts, similar)
            .OrderByDescending(x => x.Value)
            .Select(x => x.Key);
        result.PersonIds = current.Direct.Concat(fused).Distinct().Take(MaxPeople).ToList();
        result.SimilarFactIds = SimilarFactsOf(register, similarFactIds, result);
    }

    // De oplysninger, der ligner beskeden, om personerne og brugeren selv (når beskeden handler om brugeren), bedst først.
    private static List<Guid> SimilarFactsOf(PersonRegisterDto register, IReadOnlyList<Guid>? similarFactIds, PersonMentionsDto result)
    {
        if (similarFactIds is not { Count: > 0 })
        {
            return [];
        }

        var self = register.People.FirstOrDefault(x => x.IsSelf)?.Id;
        var chosen = result.PersonIds.ToHashSet();
        if (result.AboutSelf && self is { } selfId)
        {
            chosen.Add(selfId);
        }

        var owners = register.Facts.ToDictionary(x => x.Id, x => x.PersonId);
        return similarFactIds.Where(x => owners.TryGetValue(x, out var personId) && chosen.Contains(personId)).Distinct().ToList();
    }

    private static Found FindIn(PersonRegisterDto register, string? text)
    {
        var result = new PersonMentionsDto();
        if (string.IsNullOrWhiteSpace(text))
        {
            return new Found(result, [], [], false);
        }

        var tokens = Words(text);
        var used = new HashSet<int>();
        var namedSelf = false;
        var direct = new Dictionary<Guid, int>();

        void AddDirect(Guid id, int position)
        {
            if (!direct.TryGetValue(id, out var existing) || position < existing)
            {
                direct[id] = position;
            }
        }

        // 1. Navne og kaldenavne.
        foreach (var person in register.People)
        {
            foreach (var key in NameKeys(person))
            {
                var at = FindSequence(tokens, key, requireCapital: key.Length == 1 && key[0].Length <= 3);
                if (at < 0)
                {
                    continue;
                }

                for (var j = 0; j < key.Length; j++)
                {
                    used.Add(at + j);
                }

                if (person.IsSelf)
                {
                    result.AboutSelf = true;
                    namedSelf = true;
                }
                else
                {
                    AddDirect(person.Id, at);
                }
            }
        }

        // 2. Relationsord: "min datter", "vores børn", "familien".
        var relations = RelationsToSelf(register);
        if (relations.Count > 0)
        {
            var genders = register.People.ToDictionary(x => x.Id, x => x.Gender);
            var labels = relations
                .Where(x => x.Type == PersonRelationType.Other && x.Word.Length > 0)
                .Select(x => (View: x, Key: Words(x.Word).Select(w => w.Lower).ToArray()))
                .Where(x => x.Key.Length > 0)
                .ToList();

            for (var i = 0; i < tokens.Count; i++)
            {
                var word = PersonRelationWords.GetWithGenitive(tokens[i].Lower, out _);
                if (word is not null && (word.WithoutPossessive || HasPossessive(tokens, i)))
                {
                    foreach (var id in Related(relations, genders, word))
                    {
                        AddDirect(id, i);
                    }

                    used.Add(i);
                    continue;
                }

                // Brugerens egne betegnelser ved Anden: "min nabo".
                foreach (var (view, key) in labels)
                {
                    if (MatchesAt(tokens, i, key, requireCapital: false) && HasPossessive(tokens, i))
                    {
                        AddDirect(view.OtherPersonId, i);
                        for (var j = 0; j < key.Length; j++)
                        {
                            used.Add(i + j);
                        }
                    }
                }
            }
        }

        // 3. Brugeren selv.
        if (SelfPattern().IsMatch(text))
        {
            result.AboutSelf = true;
            namedSelf = true;
        }

        // 4. Ord fra oplysningerne.
        result.Words = tokens
            .Where((_, index) => !used.Contains(index))
            .SelectMany(x => x.Lower.Split('-'))
            .Where(IsContentWord)
            .Distinct()
            .ToList();

        var fromFacts = new Dictionary<Guid, (int Count, int Position)>();
        if (result.Words.Count > 0 && register.Facts.Count > 0)
        {
            var byId = register.People.ToDictionary(x => x.Id);
            var factWords = register.Facts
                .GroupBy(x => x.PersonId)
                .ToDictionary(x => x.Key, x => x.SelectMany(f => FactWords(f.Text)).ToHashSet());

            for (var w = 0; w < result.Words.Count; w++)
            {
                var word = result.Words[w];
                var matching = factWords.Where(x => x.Value.Any(f => SameWord(word, f))).Select(x => x.Key).ToList();
                if (matching.Count == 0 || matching.Count > MaxPeoplePerFactWord)
                {
                    continue;
                }

                foreach (var id in matching)
                {
                    if (!byId.TryGetValue(id, out var person))
                    {
                        continue;
                    }

                    if (person.IsSelf)
                    {
                        result.AboutSelf = true;
                    }
                    else if (!direct.ContainsKey(id))
                    {
                        fromFacts[id] = fromFacts.TryGetValue(id, out var hit) ? (hit.Count + 1, hit.Position) : (1, w);
                    }
                }
            }
        }

        var directIds = direct.OrderBy(x => x.Value).Select(x => x.Key).ToList();
        var factIds = fromFacts.OrderByDescending(x => x.Value.Count).ThenBy(x => x.Value.Position).Select(x => x.Key).ToList();
        result.PersonIds = directIds.Concat(factIds).Take(MaxPeople).ToList();
        return new Found(result, directIds, factIds, namedSelf);
    }

    // Personerne med relationsordets type, den første type, brugeren har personer med, og med ordets køn, ellers dem uden køn.
    private static IEnumerable<Guid> Related(List<PersonRelationViewDto> relations, Dictionary<Guid, PersonGender> genders, PersonRelationWordDto word)
    {
        IEnumerable<PersonRelationViewDto> ofType;
        if (word.AllTypes)
        {
            ofType = relations.Where(x => word.Types.Contains(x.Type));
        }
        else
        {
            var type = word.Types.Cast<PersonRelationType?>().FirstOrDefault(t => relations.Any(x => x.Type == t && Fits(x)));
            ofType = type is null ? [] : relations.Where(x => x.Type == type);
        }

        var candidates = ofType.ToList();
        if (word.Gender == PersonGender.Unknown)
        {
            return candidates.Select(x => x.OtherPersonId);
        }

        var exact = candidates.Where(x => genders.GetValueOrDefault(x.OtherPersonId) == word.Gender).ToList();
        return (exact.Count > 0 ? exact : candidates.Where(x => genders.GetValueOrDefault(x.OtherPersonId) == PersonGender.Unknown))
            .Select(x => x.OtherPersonId);

        bool Fits(PersonRelationViewDto view) =>
            word.Gender == PersonGender.Unknown || genders.GetValueOrDefault(view.OtherPersonId) is var gender && (gender == word.Gender || gender == PersonGender.Unknown);
    }

    // min, mit, mine eller vores højst to ord før, uden en andens (hendes, din …) eller et relationsord i ejefald ("min datters veninde") imellem.
    private static bool HasPossessive(List<Token> tokens, int index)
    {
        for (var k = index - 1; k >= 0 && k >= index - 1 - MaxWordsBetween; k--)
        {
            var word = tokens[k].Lower;
            if (Possessives.Contains(word))
            {
                return true;
            }

            if (OtherPossessives.Contains(word) || (PersonRelationWords.GetWithGenitive(word, out var form) is not null && form != word))
            {
                return false;
            }
        }

        return false;
    }

    private static bool RefersBack(string? text)
    {
        var words = Words(text);
        return words.Count > 0 && (words[0].Lower == "og" || words.Any(x => BackReferences.Contains(x.Lower)));
    }

    /// <summary>Så mange ord må en besked med "det" eller "den" have for at følge op på den forrige (step 86). En længere besked er en ny opgave.</summary>
    private const int MaxThingFollowUpWords = 12;

    /// <summary>En kort besked, der taler om "det" eller "den" fra den forrige besked, fx »Hvordan har det været det sidste døgn?« (step 86).</summary>
    private static bool RefersBackToThing(string? text)
    {
        var words = Words(text);
        return words.Count is > 0 and <= MaxThingFollowUpWords && words.Any(x => x.Lower is "det" or "den");
    }

    private static IEnumerable<string[]> NameKeys(PersonDto person)
    {
        var full = Words(person.Name).Select(x => x.Lower).ToArray();
        if (full.Length > 0)
        {
            yield return full;
        }

        if (full.Length > 1)
        {
            yield return [full[0]];
        }

        foreach (var alias in person.Aliases)
        {
            var key = Words(alias).Select(x => x.Lower).ToArray();
            if (key.Length > 0)
            {
                yield return key;
            }
        }
    }

    private static int FindSequence(List<Token> tokens, string[] key, bool requireCapital)
    {
        for (var i = 0; i + key.Length <= tokens.Count; i++)
        {
            if (MatchesAt(tokens, i, key, requireCapital))
            {
                return i;
            }
        }

        return -1;
    }

    // Ordene i key fra index, og det sidste må stå i ejefald ("Sofies").
    private static bool MatchesAt(List<Token> tokens, int index, string[] key, bool requireCapital)
    {
        if (index + key.Length > tokens.Count || (requireCapital && !char.IsUpper(tokens[index].Text[0])))
        {
            return false;
        }

        for (var j = 0; j < key.Length; j++)
        {
            var word = tokens[index + j].Lower;
            var last = j == key.Length - 1;
            if (word != key[j] && !(last && word == key[j] + "s"))
            {
                return false;
            }
        }

        return true;
    }

    private static IEnumerable<string> FactWords(string text) =>
        Words(text).SelectMany(x => x.Lower.Split('-')).Where(x => x.Length >= MinFactWordLength);

    private static bool IsContentWord(string word) =>
        word.Length >= MinFactWordLength && word.Any(char.IsLetter) && !StopWords.Contains(word) &&
        PersonRelationWords.GetWithGenitive(word, out _) is null;

    private static List<Token> Words(string? text) =>
        string.IsNullOrEmpty(text) ? [] : WordPattern().Matches(text).Select(x => new Token(x.Value, x.Value.ToLowerInvariant())).ToList();

    private readonly record struct Token(string Text, string Lower);

    // Resultatet og de to rangordninger, det er lavet af: dem, beskeden nævner (efter stedet i beskeden), og dem fra ordene i oplysningerne.
    // NamedSelf: beskeden nævner brugeren selv ved navn eller som "om mig" og ikke kun gennem ord fra brugerens oplysninger (step 79).
    private sealed record Found(PersonMentionsDto Result, List<Guid> Direct, List<Guid> FromFacts, bool NamedSelf);
}
