using System.Text.Json;
using System.Text.RegularExpressions;
using api.Managers.Conversations.Dtos;
using api.Repositories.People.Dtos;

namespace api.Managers.Conversations;

/// <summary>
/// Fremgangsmåden (step 85): de eksterne funktioner, et svar har brugt for en person, som samtalen selv gemmer som én teknisk note pr. MCP-server på
/// personen. Id-noterne (step 79) giver id'et, men ikke hvilke funktioner opgaven tog, så assistenten skulle finde dem igen næste gang. Noten har kun
/// navnene på funktionerne og deres argumenter, aldrig værdierne, fordi id'et står i id-noten, og svarenes data (fx målinger) ikke hører til i en
/// teknisk note. Noten står i personens kontekst næste gang med serverens navn, så valget af funktioner (step 84) sender serverens funktioner med.
/// Ren hjælper.
/// </summary>
public static partial class TechnicalUsageNotes
{
    /// <summary>Så mange funktioner har en note højst. Kommer der flere til, går de ældste, der ikke er brugt i svaret, ud.</summary>
    public const int MaxFunctions = 8;

    /// <summary>Så mange argumenter står der højst ved en funktion.</summary>
    public const int MaxArguments = 6;

    /// <summary>En funktion og navnene på de argumenter, den blev kaldt med.</summary>
    public sealed record Usage(string Function, IReadOnlyList<string> Arguments)
    {
        public string Text => Arguments.Count == 0 ? Function : $"{Function} ({string.Join(", ", Arguments)})";
    }

    /// <summary>De funktioner fra én server, svaret har brugt, og noten, det giver.</summary>
    public sealed record Candidate(string Source, IReadOnlyList<Usage> Functions)
    {
        /// <summary>Begyndelsen af noten. En teknisk note med samme begyndelse er noten om den samme server.</summary>
        public string Prefix => $"{Source}: funktioner, der virkede: ";

        /// <summary>Noten, fx "Dexcom: funktioner, der virkede: dexcom_family_get_all, dexcom_glucose_get (familyMemberId, hours)."</summary>
        public string Text => Prefix + string.Join(", ", Functions.Select(x => x.Text)) + ".";
    }

    /// <summary>De kald i svaret, der lykkedes, fra eksterne servere, grupperet pr. server i den rækkefølge, de blev brugt.</summary>
    public static List<Candidate> From(IEnumerable<ToolCallRecordDto> records)
    {
        var bySource = new Dictionary<string, List<Usage>>(StringComparer.Ordinal);
        var order = new List<string>();
        foreach (var record in records)
        {
            if (!record.Ok || string.IsNullOrWhiteSpace(record.Source) || !IsName(record.Name))
            {
                continue;
            }

            var source = record.Source.Trim();
            if (!bySource.TryGetValue(source, out var usages))
            {
                bySource[source] = usages = [];
                order.Add(source);
            }

            var arguments = record.Arguments.ValueKind == JsonValueKind.Object
                ? record.Arguments.EnumerateObject().Select(x => x.Name).Where(IsName).ToList()
                : [];
            Add(usages, new Usage(record.Name, arguments));
        }

        return order.Select(x => new Candidate(x, Keep(bySource[x], bySource[x]))).ToList();
    }

    /// <summary>
    /// Hvad der skal ske med candidate på en person med de tekniske noter notes: en ny note, en rettet note med de funktioner, noten havde, og de nye
    /// (Replace), eller intet, når noten allerede har dem alle.
    /// </summary>
    public static (TechnicalIdNotes.Action Action, Guid? ReplaceId, string Text) Plan(Candidate candidate, IReadOnlyList<PersonFactDto> notes)
    {
        var same = notes.FirstOrDefault(x => x.Text.StartsWith(candidate.Prefix, StringComparison.OrdinalIgnoreCase));
        if (same is null)
        {
            return (TechnicalIdNotes.Action.Add, null, candidate.Text);
        }

        var merged = Parse(same.Text[candidate.Prefix.Length..]);
        foreach (var usage in candidate.Functions)
        {
            Add(merged, usage);
        }

        var text = (candidate with { Functions = Keep(merged, candidate.Functions) }).Text;
        return string.Equals(text, same.Text, StringComparison.Ordinal)
            ? (TechnicalIdNotes.Action.Skip, null, text)
            : (TechnicalIdNotes.Action.Replace, same.Id, text);
    }

    /// <summary>Funktionerne i en note (teksten efter Prefix): "navn (a, b), navn2."</summary>
    public static List<Usage> Parse(string list)
    {
        var usages = new List<Usage>();
        list = list.TrimEnd();
        if (list.EndsWith('.'))
        {
            // Punktummet efter den sidste funktion er ikke en del af navnet.
            list = list[..^1];
        }

        foreach (Match match in UsagePattern().Matches(list))
        {
            var arguments = match.Groups[2].Success
                ? match.Groups[2].Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(IsName).ToList()
                : [];
            Add(usages, new Usage(match.Groups[1].Value, arguments));
        }

        return usages;
    }

    // Lægger en funktion til, eller argumenterne til en funktion, der står der i forvejen (uden dubletter og højst MaxArguments).
    private static void Add(List<Usage> usages, Usage usage)
    {
        var index = usages.FindIndex(x => x.Function == usage.Function);
        if (index < 0)
        {
            usages.Add(usage with { Arguments = usage.Arguments.Distinct(StringComparer.Ordinal).Take(MaxArguments).ToList() });
            return;
        }

        usages[index] = usages[index] with
        {
            Arguments = usages[index].Arguments.Concat(usage.Arguments).Distinct(StringComparer.Ordinal).Take(MaxArguments).ToList()
        };
    }

    // Højst MaxFunctions: er der flere, går de ældste ud, men aldrig dem, svaret har brugt (used).
    private static List<Usage> Keep(List<Usage> usages, IReadOnlyList<Usage> used)
    {
        var result = usages.ToList();
        for (var i = 0; result.Count > MaxFunctions && i < result.Count;)
        {
            if (used.Any(x => x.Function == result[i].Function))
            {
                i++;
            }
            else
            {
                result.RemoveAt(i);
            }
        }

        return result.Take(MaxFunctions).ToList();
    }

    // Et funktions- eller argumentnavn: bogstaver, cifre, _, - og ., højst 64 tegn, så en note aldrig får andet end navne.
    private static bool IsName(string name) => NamePattern().IsMatch(name);

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9_.\-]{0,63}$", RegexOptions.CultureInvariant)]
    private static partial Regex NamePattern();

    [GeneratedRegex(@"([A-Za-z][A-Za-z0-9_.\-]{0,63})(?: \(([^)]*)\))?", RegexOptions.CultureInvariant)]
    private static partial Regex UsagePattern();
}
