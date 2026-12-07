using api.Data.Models;
using api.Managers.People.Dtos;

namespace api.Managers.People;

/// <summary>
/// Ordene for relationer på dansk (step 75): "datter", "sønner", "min kone", "mormor", "familien" … til den relationstype og det køn, de betyder.
/// Bruges til at finde de personer, en besked handler om (PersonMentions), og til at forstå relationen, når assistenten opretter en person.
/// Ren hjælper uden afhængigheder.
/// </summary>
public static class PersonRelationWords
{
    private static readonly PersonRelationType[] FamilyTypes =
        [PersonRelationType.Spouse, PersonRelationType.Partner, PersonRelationType.Child, PersonRelationType.Parent, PersonRelationType.Sibling];

    private static readonly Dictionary<string, PersonRelationWordDto> Words = Build();

    private static readonly string[] Possessives = ["min", "mit", "mine", "vores", "brugerens"];

    /// <summary>Relationsordet, eller null. Små og store bogstaver er ens.</summary>
    public static PersonRelationWordDto? Get(string? word) =>
        string.IsNullOrWhiteSpace(word) ? null : Words.GetValueOrDefault(word.Trim().ToLowerInvariant());

    /// <summary>Ordet eller dets ejefald ("datters", "kones", "familiens") som relationsord, eller null. form er grundformen.</summary>
    public static PersonRelationWordDto? GetWithGenitive(string word, out string form)
    {
        form = word.ToLowerInvariant();
        if (Get(form) is { } exact)
        {
            return exact;
        }

        if (form.Length > 3 && form.EndsWith('s') && Get(form[..^1]) is { } genitive)
        {
            form = form[..^1];
            return genitive;
        }

        return null;
    }

    /// <summary>
    /// Det, assistenten skrev om personens relation til brugeren ("datter", "min nabo", "kone"), som type, køn og betegnelse. Et ord, der ikke er
    /// en relation, bliver Other med ordet som betegnelse ("nabo", "tandlæge"). Tomt giver null.
    /// </summary>
    public static (PersonRelationType Type, PersonGender Gender, string? Label)? Parse(string? text)
    {
        var clean = PersonTexts.Clean(text);
        var space = clean.IndexOf(' ');
        if (space > 0 && Possessives.Contains(clean[..space].ToLowerInvariant()))
        {
            clean = clean[(space + 1)..].Trim();
        }

        if (clean.Length == 0 || Possessives.Contains(clean.ToLowerInvariant()))
        {
            return null;
        }

        return Get(clean) is { AllTypes: false } word
            ? (word.Types[0], word.Gender, null)
            : (PersonRelationType.Other, PersonGender.Unknown, clean.ToLowerInvariant());
    }

    private static Dictionary<string, PersonRelationWordDto> Build()
    {
        var words = new Dictionary<string, PersonRelationWordDto>(StringComparer.Ordinal);

        void Add(PersonGender gender, PersonRelationType[] types, params string[] forms)
        {
            foreach (var form in forms)
            {
                words[form] = new PersonRelationWordDto { Types = [.. types], Gender = gender };
            }
        }

        Add(PersonGender.Female, [PersonRelationType.Child], "datter", "døtre");
        Add(PersonGender.Male, [PersonRelationType.Child], "søn", "sønner");
        Add(PersonGender.Unknown, [PersonRelationType.Child], "barn", "børn", "unger");
        Add(PersonGender.Female, [PersonRelationType.Spouse, PersonRelationType.Partner], "kone", "hustru");
        Add(PersonGender.Male, [PersonRelationType.Spouse, PersonRelationType.Partner], "mand");
        Add(PersonGender.Unknown, [PersonRelationType.Spouse, PersonRelationType.Partner], "ægtefælle");
        Add(PersonGender.Unknown, [PersonRelationType.Partner, PersonRelationType.Spouse], "kæreste", "kærester");
        Add(PersonGender.Female, [PersonRelationType.Parent], "mor", "moder", "mutter");
        Add(PersonGender.Male, [PersonRelationType.Parent], "far", "fader", "fatter");
        Add(PersonGender.Unknown, [PersonRelationType.Parent], "forældre", "forælder");
        Add(PersonGender.Female, [PersonRelationType.Sibling], "søster", "søstre", "lillesøster", "storesøster");
        Add(PersonGender.Male, [PersonRelationType.Sibling], "bror", "broder", "brødre", "lillebror", "storebror");
        Add(PersonGender.Unknown, [PersonRelationType.Sibling], "søskende");
        Add(PersonGender.Unknown, [PersonRelationType.Grandchild], "barnebarn", "børnebørn");
        Add(PersonGender.Female, [PersonRelationType.Grandparent], "bedstemor", "farmor", "mormor", "oldemor");
        Add(PersonGender.Male, [PersonRelationType.Grandparent], "bedstefar", "farfar", "morfar", "oldefar");
        Add(PersonGender.Unknown, [PersonRelationType.Grandparent], "bedsteforældre", "bedsteforælder");
        Add(PersonGender.Unknown, [PersonRelationType.Friend], "ven", "venner");
        Add(PersonGender.Female, [PersonRelationType.Friend], "veninde", "veninder");
        Add(PersonGender.Unknown, [PersonRelationType.Colleague], "kollega", "kolleger", "kollegaer");
        Add(PersonGender.Unknown, FamilyTypes, "familie");

        // Brugerens egne uden min eller vores foran: "Hvad skal børnene i weekenden?"
        foreach (var (form, types) in new[] { ("børnene", new[] { PersonRelationType.Child }), ("ungerne", [PersonRelationType.Child]), ("familien", FamilyTypes) })
        {
            words[form] = new PersonRelationWordDto { Types = [.. types], Gender = PersonGender.Unknown, WithoutPossessive = true };
        }

        foreach (var form in new[] { "familie", "familien" })
        {
            words[form].AllTypes = true;
        }

        return words;
    }
}
