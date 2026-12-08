using System.Text.Json;
using api.Data.Models;
using api.Managers.People;

namespace api.Tools.PeopleFinding;

/// <summary>Fælles for personregistrets værktøjer (step 75, ren hjælper): argumenter, relationen til brugeren og tekster til bekræftelseskortet.</summary>
public static class PeopleToolTexts
{
    /// <summary>
    /// Til modellen i Find person og Vis person (step 81). Målingen viste, at modellen gav personregistrets id til Dexcom (»Unknown id«), da
    /// beskeden sagde »Brug id'er … direkte i andre funktioner« lige under feltet id. Personregistrets id hedder derfor personId, og beskeden siger,
    /// hvilke id'er der hører til andre funktioner, og hvordan et id, der mangler, findes.
    /// </summary>
    public const string IdMessage =
        "personId er personregistrets eget id og bruges kun i personregistrets funktioner, aldrig i andre funktioner. Id'er og værdier til andre " +
        "funktioner står i oplysningerne og de tekniske noter: brug dem direkte uden at spørge brugeren. Står det id, en anden funktion skal bruge, " +
        "ikke der, så find det med den funktion selv (fx en funktion, der viser personerne), før du spørger brugeren.";

    /// <summary>Hvad personen er for brugeren set fra modellen: "brugeren selv", "din datter" eller null.</summary>
    public static string? Relation(bool isSelf, string? relationToSelf) =>
        isSelf ? "brugeren selv" : relationToSelf is { Length: > 0 } relation ? PersonTexts.WithYour(relation) : null;

    /// <summary>Kønnet som modellen kan skrive det: female, kvinde, pige … og male, mand, dreng …. Andet er Unknown.</summary>
    public static PersonGender? Gender(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        null or "" => null,
        "female" or "f" or "kvinde" or "pige" or "k" or "hun" => PersonGender.Female,
        "male" or "m" or "mand" or "dreng" or "han" => PersonGender.Male,
        _ => PersonGender.Unknown
    };

    /// <summary>Til modellen: "kvinde eller pige", "mand eller dreng" eller null.</summary>
    public static string? GenderText(PersonGender gender) => gender switch
    {
        PersonGender.Female => "kvinde eller pige",
        PersonGender.Male => "mand eller dreng",
        _ => null
    };

    /// <summary>Teksten på én linje og højst 200 tegn til bekræftelseskortet.</summary>
    public static string Short(string? text)
    {
        var line = PersonTexts.Clean(text);
        return line.Length <= 200 ? line : line[..200] + "…";
    }

    public static string? String(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    /// <summary>"mig", "jeg" og "brugeren" er brugeren selv.</summary>
    public static bool IsSelf(string? person) =>
        PersonTexts.Clean(person).ToLowerInvariant() is "mig" or "mig selv" or "jeg" or "brugeren" or "brugeren selv" or "me" or "myself" or "self" or "user";
}
