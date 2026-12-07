using api.Data.Models;
using api.Managers.People.Dtos;
using api.Repositories.People.Dtos;

namespace api.Managers.People;

/// <summary>
/// Personregistrets ord på dansk (step 73): relationens ord efter køn, den modsatte relation, genitiv, alder i dansk tid og sætningerne om, hvem
/// personerne er for hinanden. Ren hjælper uden afhængigheder, så siderne og samtalen bruger de samme ord.
/// </summary>
public static class PersonTexts
{
    /// <summary>Ordet for det, en person af kønnet er, fx Child og Female giver "datter". Other giver betegnelsen.</summary>
    public static string RelationWord(PersonRelationType type, PersonGender gender, string? label) => type switch
    {
        PersonRelationType.Spouse => Gendered(gender, "kone", "mand", "ægtefælle"),
        PersonRelationType.Partner => "kæreste",
        PersonRelationType.Child => Gendered(gender, "datter", "søn", "barn"),
        PersonRelationType.Parent => Gendered(gender, "mor", "far", "forælder"),
        PersonRelationType.Sibling => Gendered(gender, "søster", "bror", "søskende"),
        PersonRelationType.Grandchild => "barnebarn",
        PersonRelationType.Grandparent => Gendered(gender, "bedstemor", "bedstefar", "bedsteforælder"),
        PersonRelationType.Friend => Gendered(gender, "veninde", "ven", "ven"),
        PersonRelationType.Colleague => "kollega",
        _ => string.IsNullOrWhiteSpace(label) ? "bekendt" : label.Trim()
    };

    /// <summary>Den modsatte relation: er Sofie barn af Jonas, er Jonas forælder til Sofie. Resten er ens begge veje.</summary>
    public static PersonRelationType Inverse(PersonRelationType type) => type switch
    {
        PersonRelationType.Child => PersonRelationType.Parent,
        PersonRelationType.Parent => PersonRelationType.Child,
        PersonRelationType.Grandchild => PersonRelationType.Grandparent,
        PersonRelationType.Grandparent => PersonRelationType.Grandchild,
        _ => type
    };

    /// <summary>Genitiv på dansk: "Sofies", men "Jens'" og "Max'".</summary>
    public static string Genitive(string name)
    {
        var trimmed = name.Trim();
        return trimmed.Length > 0 && "sxzSXZ".Contains(trimmed[^1]) ? trimmed + "'" : trimmed + "s";
    }

    /// <summary>Dagen i dag i den givne tidszone (dansk tid på serveren).</summary>
    public static DateOnly Today(DateTime utcNow, TimeZoneInfo zone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), zone));

    /// <summary>Alderen i hele år på dagen, eller null uden fødselsdato. Født 29. februar har fødselsdag 28. februar i andre år.</summary>
    public static int? Age(DateOnly? birthDate, DateOnly today)
    {
        if (birthDate is not { } born || born > today)
        {
            return null;
        }

        var age = today.Year - born.Year;
        return born.AddYears(age) > today ? age - 1 : age;
    }

    /// <summary>"Sofie er Jonas' datter".</summary>
    public static string Sentence(string subject, string word, string objectName) => $"{subject.Trim()} er {Genitive(objectName)} {word}";

    /// <summary>
    /// En gemt relation set fra personen fromPersonId: den anden person, hvad den anden er for personen, og sætningen. Gemt som "Sofie er barn af
    /// Jonas" giver fra Jonas "Sofie er Jonas' datter" og fra Sofie "Jonas er Sofies far". Other har ingen modsat betegnelse, så fra den anden
    /// side er ordet tomt, og sætningen er den gemte.
    /// </summary>
    public static PersonRelationViewDto View(PersonRelationDto relation, Guid fromPersonId, IReadOnlyDictionary<Guid, PersonDto> people)
    {
        var storedSubject = people.GetValueOrDefault(relation.PersonId);
        var storedObject = people.GetValueOrDefault(relation.RelatedPersonId);
        var subjectName = storedSubject?.Name ?? "?";
        var objectName = storedObject?.Name ?? "?";

        if (relation.RelatedPersonId == fromPersonId)
        {
            var word = RelationWord(relation.Type, storedSubject?.Gender ?? PersonGender.Unknown, relation.Label);
            return new PersonRelationViewDto
            {
                Id = relation.Id,
                OtherPersonId = relation.PersonId,
                OtherPersonName = subjectName,
                Type = relation.Type,
                Label = relation.Label,
                Word = word,
                Sentence = Sentence(subjectName, word, objectName)
            };
        }

        var inverse = Inverse(relation.Type);
        var reversedWord = relation.Type == PersonRelationType.Other ? string.Empty : RelationWord(inverse, storedObject?.Gender ?? PersonGender.Unknown, null);
        return new PersonRelationViewDto
        {
            Id = relation.Id,
            OtherPersonId = relation.RelatedPersonId,
            OtherPersonName = objectName,
            Type = inverse,
            Label = relation.Label,
            Word = reversedWord,
            Sentence = reversedWord.Length > 0
                ? Sentence(objectName, reversedWord, subjectName)
                : Sentence(subjectName, RelationWord(relation.Type, PersonGender.Unknown, relation.Label), objectName)
        };
    }

    /// <summary>Relationen set fra brugeren med "din" eller "dit" foran: "din datter", "dit barn", "din nabo" (step 75).</summary>
    public static string WithYour(string word) => (word is "barn" or "barnebarn" ? "dit " : "din ") + word;

    /// <summary>Teksten med ét mellemrum mellem ordene og uden mellemrum i enderne.</summary>
    public static string Clean(string? text) =>
        string.Join(' ', (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string Gendered(PersonGender gender, string female, string male, string unknown) => gender switch
    {
        PersonGender.Female => female,
        PersonGender.Male => male,
        _ => unknown
    };
}
