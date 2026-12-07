using api.Tools.Mcp;

namespace api.Managers.Conversations;

/// <summary>
/// Navnet på den funktion, modellen mente (step 77). Et MCP-værktøjs funktion hedder serverens navn og værktøjets navn
/// ("dexcom_family_get_all", McpFunctionNames), men en lille model skriver af og til kun værktøjets navn ("family_get_all") og får så
/// "Funktionen findes ikke" (målingen mod gemma4:e4b-it-qat med et tomt personregister: 3 af 12 blodsukkerspørgsmål stoppede dér). Findes navnet
/// ikke blandt de tilbudte funktioner, og giver præcis én MCP-server navnet med sit præfiks, er det den funktion. Kun hele værktøjsnavne tæller
/// ("all" er ikke "family_get_all"). Ellers tæller ental og flertal ikke, og heller ikke store og små bogstaver: i samme måling kaldte modellen
/// "find_person" og fik "Funktionen findes ikke", fordi funktionen hedder "find_people" (de andre personfunktioner hedder get_person,
/// add_person_fact og create_person), og gav så op. Passer præcis én tilbudt funktion, er det den. Ellers er navnet, som det er, og kaldet afvises
/// som før. Kaldet har de samme tilladelser og den samme bekræftelse som modellens egne. Ren hjælper.
/// </summary>
public static class ToolCallName
{
    /// <summary>En tilbudt funktion: navnet og MCP-serverens navn (null for de indbyggede værktøjer).</summary>
    public sealed record Offered(string Function, string? Source);

    public static string Resolve(IReadOnlyCollection<Offered> offered, string name)
    {
        if (string.IsNullOrWhiteSpace(name) || offered.Any(x => x.Function == name))
        {
            return name;
        }

        var matches = offered.Where(x => x.Source is not null && x.Function == McpFunctionNames.Create(x.Source, name)).Take(2).ToList();
        if (matches.Count == 1)
        {
            return matches[0].Function;
        }

        var key = Singular(name);
        var similar = offered.Where(x => Singular(x.Function) == key).Take(2).ToList();
        return similar.Count == 1 ? similar[0].Function : name;
    }

    /// <summary>Navnet med små bogstaver og hvert ord i ental: "find_people" og "find_person" giver begge "find_person".</summary>
    private static string Singular(string name) => string.Join('_', name.Trim().ToLowerInvariant().Split('_').Select(SingularWord));

    private static string SingularWord(string word) => word switch
    {
        "people" => "person",
        "children" => "child",
        _ when word.Length > 4 && word.EndsWith("ies", StringComparison.Ordinal) => word[..^3] + "y",
        _ when word.Length > 3 && word.EndsWith('s') && !word.EndsWith("ss", StringComparison.Ordinal) => word[..^1],
        _ => word
    };
}
