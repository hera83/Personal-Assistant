using api.Data.Models;
using api.Extensions;
using api.Managers.Documents;
using api.Managers.Embeddings;
using api.Managers.People.Dtos;
using api.Repositories.People.Dtos;

namespace api.Managers.People;

/// <summary>
/// Opslag til assistentens værktøjer (step 75): Find person søger på navne (også dem, der ligner), relationsord ("datter", "min kone"), brugeren
/// selv, ord i oplysningerne og fra step 76 oplysninger, der betyder det samme som søgningen (rollen Embeddings), og Vis person og Tilføj oplysning om person finder én person ud fra navnet, id'et eller "mig". Fejlene er skrevet
/// til modellen og siger, hvad den kan gøre. Navne, der ligner, sammenlignes med reglerne fra dokumenternes navne (DocumentNameMatcher).
/// </summary>
public partial class PersonManager
{
    /// <summary>Find person giver højst så mange personer.</summary>
    public const int MaxFindResults = 20;

    /// <summary>Find person giver højst så mange oplysninger pr. person.</summary>
    public const int MaxFactsPerFound = 10;

    /// <summary>Står foran en teknisk note (step 78) blandt oplysningerne i Find person, så modellen kan se, at den er dens egen.</summary>
    public const string TechnicalNotePrefix = "Teknisk note: ";

    /// <summary>Find person bruger højst så mange oplysninger, der ligner søgningen (step 76).</summary>
    public const int MaxSimilarFacts = 20;

    private static readonly HashSet<string> SelfWords = ["mig", "mig selv", "jeg", "brugeren", "brugeren selv", "me", "myself", "self", "user"];

    public async Task<List<PersonFoundDto>> FindAsync(Guid userId, string? query, int maxResults, CancellationToken cancellationToken = default)
    {
        var register = await people.GetRegisterAsync(userId, cancellationToken);
        var take = Math.Clamp(maxResults, 1, MaxFindResults);
        var clean = PersonTexts.Clean(query);
        if (clean.Length == 0)
        {
            return register.People.Take(take).Select(x => Found(register, x, [], withFacts: false)).ToList();
        }

        var scores = new Dictionary<Guid, double>();
        void Add(Guid id, double score) => scores[id] = Math.Max(scores.GetValueOrDefault(id), score);

        // Navne, kaldenavne, relationsord og brugeren selv. "datter" alene betyder brugerens datter.
        var mentions = PersonMentions.Find(register, clean);
        if (mentions.PersonIds.Count == 0 && !mentions.AboutSelf)
        {
            mentions = PersonMentions.Find(register, "min " + clean);
        }

        var self = register.People.FirstOrDefault(x => x.IsSelf);
        if (mentions.AboutSelf && self is not null)
        {
            Add(self.Id, 3);
        }

        for (var i = 0; i < mentions.PersonIds.Count; i++)
        {
            Add(mentions.PersonIds[i], 3 - i * 0.01);
        }

        // Navne, der ligner (et navn hørt eller skrevet lidt forkert).
        foreach (var person in register.People)
        {
            var score = Names(person).Max(x => DocumentNameMatcher.Score(clean, x));
            if (score >= DocumentNameMatcher.SimilarScore)
            {
                Add(person.Id, 1 + score);
            }
        }

        // Ord i oplysningerne, uden grænsen for, hvor mange personer et ord må passe til: her har brugeren selv bedt om at søge. Flest oplysninger
        // med ordene først.
        var words = PersonMentions.ContentWords(clean);
        var byWords = words.Count == 0
            ? []
            : register.Facts.GroupBy(x => x.PersonId)
                .Select(group => (PersonId: group.Key, Count: group.Count(fact => Matches(fact.Text, words))))
                .Where(x => x.Count > 0)
                .OrderByDescending(x => x.Count)
                .Select(x => x.PersonId)
                .ToList();

        // Oplysninger, der betyder det samme som søgningen (step 76), bedste først. Uden rollen Embeddings og under tale kun ordene.
        var similar = await SimilarFactsAsync(userId, clean, register, cancellationToken);
        var owners = register.Facts.ToDictionary(x => x.Id, x => x.PersonId);
        var bySimilarity = similar.Where(owners.ContainsKey).Select(x => owners[x]).Distinct().ToList();

        // De to rangordninger lægges sammen (Reciprocal Rank Fusion) og får en score under navnene, så et navn altid går først.
        var fused = VectorMath.Fuse<Guid>(byWords, bySimilarity).OrderByDescending(x => x.Value).Select(x => x.Key).ToList();
        for (var i = 0; i < fused.Count; i++)
        {
            Add(fused[i], 0.9 - i * 0.001);
        }

        var similarRank = similar.Select((id, index) => (id, index)).ToDictionary(x => x.id, x => x.index);
        var byId = register.People.ToDictionary(x => x.Id);
        return scores
            .Where(x => byId.ContainsKey(x.Key))
            .OrderByDescending(x => x.Value)
            .Take(take)
            .Select(x => Found(register, byId[x.Key], words, withFacts: true, similarRank))
            .ToList();
    }

    // Brugerens oplysninger, hvis embedding ligner søgningen, bedste først, eller ingen, når der ikke kan laves en vektor.
    private async Task<List<Guid>> SimilarFactsAsync(Guid userId, string query, PersonRegisterDto register, CancellationToken cancellationToken)
    {
        if (register.Facts.Count == 0)
        {
            return [];
        }

        var vector = await EmbeddingQuery.CreateAsync(query, modelRoles, adapters, voiceActivity, configuration, logger, cancellationToken);
        return vector is null
            ? []
            : (await people.GetSimilarFactsAsync(userId, vector, MaxSimilarFacts, cancellationToken)).Select(x => x.FactId).ToList();
    }

    public async Task<PersonLookupDto> LookUpAsync(Guid userId, string? person, CancellationToken cancellationToken = default)
    {
        var query = PersonTexts.Clean(person);
        if (query.Length == 0)
        {
            return Failed("Skriv personens navn, som brugeren sagde det, id'et fra find_people eller »mig« for brugeren selv.");
        }

        var register = await people.GetRegisterAsync(userId, cancellationToken);
        if (Guid.TryParse(query, out var id))
        {
            return register.People.FirstOrDefault(x => x.Id == id) is { } withId
                ? new PersonLookupDto { Person = withId }
                : Failed($"Der er ingen person med id'et {id} i personregistret. Find personerne og deres id med find_people.");
        }

        var self = register.People.FirstOrDefault(x => x.IsSelf);
        if (SelfWords.Contains(query.ToLowerInvariant()))
        {
            return self is not null
                ? new PersonLookupDto { Person = self }
                : Failed("Brugeren er ikke i personregistret. Brugeren kan oprette sig selv og markere Det er mig under Hukommelse → Personregister.");
        }

        // Det samme navn, fornavn eller kaldenavn uden forskel på store og små bogstaver, mellemrum og tegn.
        var key = DocumentNameMatcher.Key(query);
        var exact = register.People.Where(x => Names(x).Any(name => DocumentNameMatcher.Key(name) == key)).ToList();
        if (exact.Count == 1)
        {
            return new PersonLookupDto { Person = exact[0] };
        }

        if (exact.Count > 1)
        {
            return Failed($"Flere personer i personregistret hedder »{query}«: {Describe(register, exact)}. Kald igen med id'et for den rigtige, " +
                          "eller spørg brugeren, hvem der menes.");
        }

        // Et relationsord: "min datter", "datter", "min kone".
        var mentions = PersonMentions.Find(register, query);
        if (mentions.PersonIds.Count == 0 && !mentions.AboutSelf)
        {
            mentions = PersonMentions.Find(register, "min " + query);
        }

        var related = mentions.PersonIds.Select(x => register.People.First(p => p.Id == x)).ToList();
        if (related.Count == 0 && mentions.AboutSelf && self is not null)
        {
            related.Add(self);
        }

        if (related.Count == 1)
        {
            return new PersonLookupDto { Person = related[0], MatchedFrom = query };
        }

        if (related.Count > 1)
        {
            return Failed($"»{query}« passer til flere personer: {Describe(register, related)}. Kald igen med navnet eller id'et for den rigtige, " +
                          "eller spørg brugeren, hvem der menes.");
        }

        // Et navn, der ligner. Et sikkert navn bruges, ellers foreslås de navne, der ligner.
        var similar = register.People
            .Select(x => (Person: x, Score: Names(x).Max(name => DocumentNameMatcher.Score(query, name))))
            .Where(x => x.Score >= DocumentNameMatcher.SimilarScore)
            .OrderByDescending(x => x.Score)
            .Take(5)
            .ToList();
        if (similar.Count > 0 && similar[0].Score >= DocumentNameMatcher.SureScore &&
            (similar.Count == 1 || similar[0].Score - similar[1].Score >= DocumentNameMatcher.SureGap))
        {
            return new PersonLookupDto { Person = similar[0].Person, MatchedFrom = query };
        }

        return similar.Count > 0
            ? Failed($"Personen »{query}« findes ikke i personregistret. Navne, der ligner: {Describe(register, similar.Select(x => x.Person).ToList())}. " +
                     "Spørg brugeren, om det er en af dem.")
            : Failed($"Personen »{query}« findes ikke i personregistret. Find personerne med find_people, eller opret personen med create_person, " +
                     "når brugeren beder om det.");
    }

    // Personen med alder, relationen til brugeren og oplysningerne: dem, der ligner søgningen (bedst først), så dem med ordene.
    private PersonFoundDto Found(PersonRegisterDto register, PersonDto person, List<string> words, bool withFacts,
        IReadOnlyDictionary<Guid, int>? similarRank = null)
    {
        var facts = register.Facts.Where(x => x.PersonId == person.Id).ToList();
        return new PersonFoundDto
        {
            Person = person,
            Age = PersonTexts.Age(person.BirthDate, Today()),
            RelationToSelf = RelationToSelf(register, person),
            FactCount = facts.Count,
            Facts = withFacts
                ? facts
                    .OrderBy(x => similarRank?.TryGetValue(x.Id, out var rank) == true ? rank
                        : Matches(x.Text, words) ? int.MaxValue - 1
                        : int.MaxValue)
                    .Take(MaxFactsPerFound)
                    .Select(x => x.Kind == PersonFactKind.Technical ? TechnicalNotePrefix + x.Text : x.Text)
                    .ToList()
                : []
        };
    }

    private static string? RelationToSelf(PersonRegisterDto register, PersonDto person)
    {
        var self = register.People.FirstOrDefault(x => x.IsSelf);
        return self is null
            ? null
            : RelationToSelf(person, self, register.Relations, register.People.ToDictionary(x => x.Id));
    }

    // "Sofie Hansen (din datter, id …), Sofie Jensen (id …)".
    private static string Describe(PersonRegisterDto register, List<PersonDto> found) =>
        string.Join(", ", found.Select(x => RelationToSelf(register, x) is { } relation
            ? $"{x.Name} ({PersonTexts.WithYour(relation)}, id {x.Id})"
            : $"{x.Name} (id {x.Id})"));

    private static bool Matches(string fact, List<string> words) =>
        words.Count > 0 && PersonMentions.ContentWords(fact).Any(f => words.Any(w => PersonMentions.SameWord(w, f)));

    // Navnet, fornavnet og kaldenavnene.
    private static IEnumerable<string> Names(PersonDto person)
    {
        yield return person.Name;
        var space = person.Name.IndexOf(' ');
        if (space > 0)
        {
            yield return person.Name[..space];
        }

        foreach (var alias in person.Aliases)
        {
            yield return alias;
        }
    }

    private static PersonLookupDto Failed(string error) => new() { Error = error };
}
