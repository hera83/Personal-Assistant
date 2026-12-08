using System.Text.Json;
using System.Text.RegularExpressions;
using api.Managers.Conversations.Dtos;
using api.Repositories.People.Dtos;

namespace api.Managers.Conversations;

/// <summary>
/// De id'er, et svar har brugt i eksterne funktioner (MCP-servere), som samtalen selv gemmer som tekniske noter på den person, beskeden handler om
/// (step 79). Brugeren vil have, at assistenten bygger sin egen hjælp op, og målingerne har vist, at den lille model sjældent kalder en funktion af sig
/// selv. Kun kald, der lykkedes, fra en ekstern server og kun argumenter, hvis navn er et id (id, familyMemberId, user_id …), og hvis værdi ligner et
/// id (højst MaxValueLength tegn uden mellemrum og med mindst ét ciffer). Har svaret brugt to forskellige værdier for det samme argument, ved vi ikke,
/// hvilken der hører til personen, og ingen af dem gemmes. Datoer og andre argumenter gemmes ikke, fordi de skifter. Ren hjælper.
/// </summary>
public static partial class TechnicalIdNotes
{
    /// <summary>Et id skal være højst så langt.</summary>
    public const int MaxValueLength = 100;

    /// <summary>Et id, svaret har brugt i en ekstern funktion, og noten, det giver.</summary>
    public sealed record Candidate(string Source, string Argument, string Value, string Function)
    {
        /// <summary>Begyndelsen af noten. En teknisk note med samme begyndelse er en note om det samme argument i den samme server.</summary>
        public string Prefix => $"{Source}: {Argument} er »";

        /// <summary>Noten, fx "Dexcom: familyMemberId er »0f3c-test« (bruges fx i dexcom_family_get_values)."</summary>
        public string Text => $"{Prefix}{Value}« (bruges fx i {Function}).";
    }

    /// <summary>Hvad der skal ske med en kandidat i forhold til personens tekniske noter.</summary>
    public enum Action
    {
        /// <summary>Noten findes allerede, eller værdien står i en anden note. Intet gemmes.</summary>
        Skip,

        /// <summary>En ny note.</summary>
        Add,

        /// <summary>En note om det samme argument har en anden værdi og rettes (Plan.ReplaceId).</summary>
        Replace
    }

    /// <summary>Id'erne fra de kald i svaret, der lykkedes, fra eksterne servere, ét pr. server og argument.</summary>
    public static List<Candidate> From(IEnumerable<ToolCallRecordDto> records)
    {
        var found = new Dictionary<(string Source, string Argument), Candidate?>();
        foreach (var record in records)
        {
            if (!record.Ok || string.IsNullOrWhiteSpace(record.Source) || record.Arguments.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            foreach (var argument in record.Arguments.EnumerateObject())
            {
                if (!IsIdName(argument.Name) || Value(argument.Value) is not { } value)
                {
                    continue;
                }

                var key = (record.Source.Trim(), argument.Name);
                if (!found.TryGetValue(key, out var existing))
                {
                    found[key] = new Candidate(key.Item1, argument.Name, value, record.Name);
                }
                else if (existing is not null && existing.Value != value)
                {
                    // To forskellige værdier for det samme argument: vi ved ikke, hvilken der hører til personen.
                    found[key] = null;
                }
            }
        }

        return found.Values.OfType<Candidate>().ToList();
    }

    /// <summary>
    /// Hvad der skal ske med candidate på en person med de tekniske noter notes. otherNotes er de andre personers tekniske noter: står værdien
    /// dér, hører id'et til en anden, og intet gemmes.
    /// </summary>
    public static (Action Action, Guid? ReplaceId) Plan(Candidate candidate, IReadOnlyList<PersonFactDto> notes, IEnumerable<PersonFactDto> otherNotes)
    {
        if (notes.Any(x => x.Text.Contains(candidate.Value, StringComparison.Ordinal)) ||
            otherNotes.Any(x => x.Text.Contains(candidate.Value, StringComparison.Ordinal)))
        {
            return (Action.Skip, null);
        }

        var same = notes.FirstOrDefault(x => x.Text.StartsWith(candidate.Prefix, StringComparison.OrdinalIgnoreCase));
        return same is null ? (Action.Add, null) : (Action.Replace, same.Id);
    }

    /// <summary>Om et argument er et id: "id", et navn, der ender på Id eller ID (familyMemberId), eller på _id (user_id).</summary>
    public static bool IsIdName(string name) => IdName().IsMatch(name);

    // Værdien, når den ligner et id: tekst eller et tal, højst MaxValueLength tegn uden mellemrum og med mindst ét ciffer, ellers null.
    private static string? Value(JsonElement element)
    {
        var value = element.ValueKind switch
        {
            JsonValueKind.String => element.GetString()?.Trim(),
            JsonValueKind.Number => element.GetRawText(),
            _ => null
        };

        return value is { Length: > 0 and <= MaxValueLength } && !value.Any(char.IsWhiteSpace) && value.Any(char.IsDigit) &&
               !value.Contains('»') && !value.Contains('«')
            ? value
            : null;
    }

    [GeneratedRegex(@"^(?i:id)$|[a-z0-9](?:Id|ID)$|(?i:_id)$", RegexOptions.CultureInvariant)]
    private static partial Regex IdName();
}
