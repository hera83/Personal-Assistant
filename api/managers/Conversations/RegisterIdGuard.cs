using System.Text.Json;
using System.Text.RegularExpressions;
using api.Repositories.People.Dtos;

namespace api.Managers.Conversations;

/// <summary>
/// Personregistrets egne id'er bruges kun i personregistrets funktioner (step 86). Målingen med et begrænset antal funktioner viste, at
/// gemma4:e4b-it-qat slog personen op med find_people og gav personId til en ekstern funktion: Dexcom svarede »Unknown id.«, og modellen gav op
/// eller gemte personId som en teknisk note. Hjælperen finder et af registrets id'er i argumenterne, og beskederne siger, hvad modellen skal gøre
/// i stedet. Ren hjælper uden I/O: samtalen slår registret op, kun når argumenterne har en GUID.
/// </summary>
public static partial class RegisterIdGuard
{
    /// <summary>Højst så mange funktioner nævnes i beskeden om, hvor serverens eget id findes.</summary>
    public const int MaxListFunctions = 2;

    /// <summary>Et af registrets id'er: en person (personId) eller en oplysning eller teknisk note (noteId) og personens navn.</summary>
    public sealed record RegisterId(Guid Id, string Field, string PersonName);

    /// <summary>En funktion, som et kald kan få i stedet: navnet og JSON-skemaet.</summary>
    public sealed record FunctionInfo(string Name, JsonElement Schema);

    [GeneratedRegex(@"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}")]
    private static partial Regex GuidPattern();

    /// <summary>GUID'erne i tekstværdierne, også i objekter og lister. Kun værdien for <paramref name="onlyProperty"/>, når den er givet.</summary>
    public static List<Guid> Guids(JsonElement arguments, string? onlyProperty = null)
    {
        var found = new List<Guid>();
        if (arguments.ValueKind != JsonValueKind.Object)
        {
            return found;
        }

        if (onlyProperty is not null)
        {
            if (arguments.TryGetProperty(onlyProperty, out var value))
            {
                Collect(value, found);
            }

            return found;
        }

        Collect(arguments, found);
        return found;
    }

    private static void Collect(JsonElement element, List<Guid> found)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                foreach (Match match in GuidPattern().Matches(element.GetString() ?? string.Empty))
                {
                    if (Guid.TryParse(match.Value, out var guid) && !found.Contains(guid))
                    {
                        found.Add(guid);
                    }
                }

                break;
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    Collect(property.Value, found);
                }

                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    Collect(item, found);
                }

                break;
        }
    }

    /// <summary>Det første af GUID'erne, der er en person eller en oplysning i registret, eller null.</summary>
    public static RegisterId? Find(IEnumerable<Guid> guids, PersonRegisterDto register)
    {
        foreach (var guid in guids)
        {
            if (register.People.FirstOrDefault(x => x.Id == guid) is { } person)
            {
                return new RegisterId(guid, "personId", person.Name);
            }

            if (register.Facts.FirstOrDefault(x => x.Id == guid) is { } fact)
            {
                var name = register.People.FirstOrDefault(x => x.Id == fact.PersonId)?.Name ?? "personen";
                return new RegisterId(guid, "noteId", name);
            }
        }

        return null;
    }

    /// <summary>
    /// De funktioner i samme server, der kan finde serverens egne id'er: dem uden påkrævede parametre, de mest sandsynlige lister først
    /// (navne med »all«, »list«, »members« eller »find«), højst <see cref="MaxListFunctions"/>.
    /// </summary>
    public static List<string> ListFunctions(IEnumerable<FunctionInfo> functions, string calledFunction) =>
        [.. functions
            .Where(x => !string.Equals(x.Name, calledFunction, StringComparison.Ordinal) && !HasRequired(x.Schema))
            .OrderBy(x => ListRank(x.Name))
            .ThenBy(x => x.Name, StringComparer.Ordinal)
            .Take(MaxListFunctions)
            .Select(x => x.Name)];

    private static bool HasRequired(JsonElement schema) =>
        schema.ValueKind == JsonValueKind.Object && schema.TryGetProperty("required", out var required)
        && required.ValueKind == JsonValueKind.Array && required.GetArrayLength() > 0;

    private static int ListRank(string name)
    {
        var lower = name.ToLowerInvariant();
        return lower.Contains("all") || lower.Contains("list") ? 0
            : lower.Contains("member") || lower.Contains("people") || lower.Contains("users") ? 1
            : lower.Contains("find") || lower.Contains("search") ? 2
            : 3;
    }

    /// <summary>Fejlen til modellen, når et kald af en ekstern funktion har registrets id. Kaldet sendes ikke til serveren.</summary>
    public static string ExternalMessage(RegisterId id, string source, string function, IReadOnlyList<string> listFunctions)
    {
        var what = Describe(id);
        var how = listFunctions.Count > 0
            ? $"Kald {string.Join(" eller ", listFunctions)}, find {id.PersonName} der, og kald så {function} igen med det id, {source} giver."
            : $"Find det id, {source} bruger for {id.PersonName}, med en anden af {source}s funktioner (find_functions kan finde dem), eller spørg brugeren.";
        return $"»{id.Id}« er {what} og kan ikke bruges i {source}. {source} har sine egne id'er. {how}";
    }

    /// <summary>
    /// Fejlen til modellen, når en tekst, der skal gemmes på en person (en teknisk note eller en oplysning), indeholder registrets id. Teksten
    /// gemmes ikke, og brugeren bliver ikke spurgt.
    /// </summary>
    public static string SavedTextMessage(RegisterId id) =>
        $"Teksten indeholder {Describe(id)}. Det bruges kun i personregistrets funktioner og hører ikke til i en oplysning eller en teknisk note. "
        + "Skal du gemme et id til en ekstern funktion (fx en MCP-server), så find det id, tjenesten selv bruger, med en af tjenestens funktioner, "
        + "der viser personerne, og gem det som en teknisk note.";

    private static string Describe(RegisterId id) => id.Field == "personId"
        ? $"personregistrets eget id (personId) for {id.PersonName}"
        : $"id'et på en oplysning eller teknisk note om {id.PersonName} i personregistret (noteId)";
}
