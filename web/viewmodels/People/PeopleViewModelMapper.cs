using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using web.Extensions;
using web.Services.AssistantApi.Dtos.People;

namespace web.ViewModels.People;

public static class PeopleViewModelMapper
{
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    /// <summary>Kønnene i den rækkefølge, de vises. Ordene passer til både børn og voksne.</summary>
    private static readonly (string Value, string Label)[] Genders =
    [
        (PersonGenders.Female, "Pige eller kvinde"),
        (PersonGenders.Male, "Dreng eller mand"),
        (PersonGenders.Unknown, "Ikke angivet")
    ];

    /// <summary>Relationstyperne med navnet på dansk, som de vises i Hvem er personen for dig? og Tilføj relation.</summary>
    private static readonly (string Value, string Label)[] RelationTypes =
    [
        (PersonRelationTypes.Spouse, "Ægtefælle"),
        (PersonRelationTypes.Partner, "Kæreste"),
        (PersonRelationTypes.Child, "Barn"),
        (PersonRelationTypes.Parent, "Forælder"),
        (PersonRelationTypes.Sibling, "Søskende"),
        (PersonRelationTypes.Grandchild, "Barnebarn"),
        (PersonRelationTypes.Grandparent, "Bedsteforælder"),
        (PersonRelationTypes.Friend, "Ven eller veninde"),
        (PersonRelationTypes.Colleague, "Kollega"),
        (PersonRelationTypes.Other, "Anden")
    ];

    public static IndexPeopleViewModel ToIndexPeopleViewModel(this PeopleOverviewDto overview, string? message, string? error) => new()
    {
        LearningAndMemory = overview.LearningAndMemory,
        HasSelf = overview.People.Any(x => x.IsSelf),
        People = overview.People.Select(ToListItem).ToList(),
        Message = message,
        Error = error
    };

    public static NewPeopleViewModel Refill(this NewPeopleViewModel model, bool hasSelf)
    {
        model.HasSelf = hasSelf;
        model.GenderOptions = GenderList(model.Gender);
        model.RelationOptions = [new SelectListItem("Ikke valgt", string.Empty, string.IsNullOrEmpty(model.RelationToSelf)), .. RelationList(model.RelationToSelf)];
        return model;
    }

    public static EditPeopleViewModel Refill(this EditPeopleViewModel model)
    {
        model.GenderOptions = GenderList(model.Gender);
        return model;
    }

    public static EditPeopleViewModel ToEditPeopleViewModel(this PersonDetailsDto person) => new EditPeopleViewModel
    {
        Id = person.Id,
        Name = person.Name,
        Aliases = person.Aliases.Count == 0 ? null : string.Join(", ", person.Aliases),
        Gender = person.Gender,
        BirthDate = person.BirthDate,
        IsSelf = person.IsSelf
    }.Refill();

    /// <summary>
    /// Personens side. people er hele registret, så Tilføj relation kun tilbyder personer, der ikke allerede har en relation til personen.
    /// newFact og newRelation er formularerne, som de stod, når en tilføjelse fejlede.
    /// </summary>
    public static DetailsPeopleViewModel ToDetailsPeopleViewModel(this PersonDetailsDto person, PeopleOverviewDto people, string? message, string? error)
    {
        var related = person.Relations.Select(x => x.OtherPersonId).ToHashSet();
        var chips = new List<string>();
        if (person.Age is { } age)
        {
            chips.Add(AgeText(age));
        }

        if (person.BirthDate is { } birthDate)
        {
            chips.Add("Født " + birthDate.ToString("d. MMMM yyyy", Danish));
        }

        if (person.Gender != PersonGenders.Unknown)
        {
            chips.Add(GenderLabel(person.Gender));
        }

        if (person.Aliases.Count > 0)
        {
            chips.Add("Kaldes også " + JoinNames(person.Aliases));
        }

        return new DetailsPeopleViewModel
        {
            Id = person.Id,
            Name = person.Name,
            IsSelf = person.IsSelf,
            LearningAndMemory = person.LearningAndMemory,
            RelationText = RelationText(person.IsSelf, person.RelationToSelf),
            Chips = chips,
            NameGenitive = Genitive(person.Name),
            Facts = person.Facts.Select(ToFactViewModel).ToList(),
            TechnicalNotes = person.TechnicalNotes.Select(ToFactViewModel).ToList(),
            Relations = person.Relations.Select(x => new PersonRelationViewModel
            {
                Id = x.Id,
                OtherPersonId = x.OtherPersonId,
                OtherPersonName = x.OtherPersonName,
                Sentence = x.Sentence
            }).ToList(),
            OtherPeople = people.People
                .Where(x => x.Id != person.Id && !related.Contains(x.Id))
                .Select(x => new SelectListItem(x.IsSelf ? $"{x.Name} (dig)" : x.Name, x.Id.ToString()))
                .ToList(),
            RelationTypeOptions = [new SelectListItem("Vælg", string.Empty), .. RelationList(null).Select(x => new SelectListItem(x.Text.ToLower(Danish), x.Value))],
            Message = message,
            Error = error
        };
    }

    public static EditFactPeopleViewModel ToEditFactPeopleViewModel(this PersonFactDto fact, PersonDetailsDto person) => new()
    {
        Id = person.Id,
        FactId = fact.Id,
        PersonName = person.Name,
        Text = fact.Text
    };

    public static CreatePersonRequestDto ToCreatePersonRequestDto(this NewPeopleViewModel model) => new()
    {
        Name = model.Name.Trim(),
        Aliases = SplitAliases(model.Aliases),
        Gender = model.Gender,
        BirthDate = model.BirthDate,
        IsSelf = model.IsSelf,
        RelationToSelf = model.IsSelf || string.IsNullOrWhiteSpace(model.RelationToSelf) ? null : model.RelationToSelf,
        RelationToSelfLabel = model.RelationToSelf == PersonRelationTypes.Other ? model.RelationToSelfLabel?.Trim() : null,
        Facts = (model.Facts ?? string.Empty).Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0).ToList()
    };

    public static UpdatePersonRequestDto ToUpdatePersonRequestDto(this EditPeopleViewModel model) => new()
    {
        Name = model.Name.Trim(),
        Aliases = SplitAliases(model.Aliases),
        Gender = model.Gender,
        BirthDate = model.BirthDate,
        IsSelf = model.IsSelf
    };

    public static EditTechnicalNotePeopleViewModel ToEditTechnicalNotePeopleViewModel(this PersonFactDto note, PersonDetailsDto person) => new()
    {
        Id = person.Id,
        NoteId = note.Id,
        PersonName = person.Name,
        Text = note.Text
    };

    public static PersonFactRequestDto ToPersonFactRequestDto(this AddFactPeopleViewModel model) => new() { Text = model.Text.Trim() };

    public static PersonFactRequestDto ToPersonFactRequestDto(this EditFactPeopleViewModel model) => new() { Text = model.Text.Trim() };

    /// <summary>Tilføj teknisk note (step 80): samme endpoint som oplysninger med slagsen Technical.</summary>
    public static PersonFactRequestDto ToPersonFactRequestDto(this AddTechnicalNotePeopleViewModel model) => new()
    {
        Text = model.Text.Trim(),
        Kind = PersonFactKinds.Technical
    };

    public static PersonFactRequestDto ToPersonFactRequestDto(this EditTechnicalNotePeopleViewModel model) => new() { Text = model.Text.Trim() };

    public static AddPersonRelationRequestDto ToAddPersonRelationRequestDto(this AddRelationPeopleViewModel model) => new()
    {
        OtherPersonId = model.OtherPersonId,
        Type = model.Type,
        Label = model.Type == PersonRelationTypes.Other ? model.Label?.Trim() : null
    };

    /// <summary>"Dig", "Din datter", "Dit barnebarn", eller null, når personen ikke har en relation til brugeren.</summary>
    public static string? RelationText(bool isSelf, string? relationToSelf)
    {
        if (isSelf)
        {
            return "Dig";
        }

        if (string.IsNullOrWhiteSpace(relationToSelf))
        {
            return null;
        }

        var word = relationToSelf.Trim();
        return (word.EndsWith("barn", StringComparison.OrdinalIgnoreCase) ? "Dit " : "Din ") + word;
    }

    /// <summary>"11 år", og "Under 1 år" for de mindste.</summary>
    public static string AgeText(int age) => age < 1 ? "Under 1 år" : $"{age} år";

    /// <summary>Ejefald på dansk: "Sofies", men "Jens'".</summary>
    public static string Genitive(string name)
    {
        var trimmed = name.Trim();
        return trimmed.Length > 0 && "sxzSXZ".Contains(trimmed[^1]) ? trimmed + "'" : trimmed + "s";
    }

    private static PersonListItemViewModel ToListItem(PersonListItemDto person)
    {
        var meta = new List<string>();
        if (person.Age is { } age)
        {
            meta.Add(AgeText(age));
        }

        meta.Add(person.FactCount switch
        {
            0 => "Ingen oplysninger",
            1 => "1 oplysning",
            _ => $"{person.FactCount} oplysninger"
        });

        if (person.TechnicalNoteCount > 0)
        {
            meta.Add(person.TechnicalNoteCount == 1 ? "1 teknisk note" : $"{person.TechnicalNoteCount} tekniske noter");
        }

        return new PersonListItemViewModel
        {
            Id = person.Id,
            Name = person.Name,
            IsSelf = person.IsSelf,
            RelationText = RelationText(person.IsSelf, person.RelationToSelf),
            MetaText = string.Join(" · ", meta),
            AliasesText = person.Aliases.Count == 0 ? null : "Kaldes også " + JoinNames(person.Aliases)
        };
    }

    private static PersonFactViewModel ToFactViewModel(PersonFactDto fact) => new()
    {
        Id = fact.Id,
        Text = fact.Text,
        FromAssistant = fact.Source == PersonGenders.FromAssistant,
        UpdatedText = fact.UpdatedAt.ToLocalDisplay()
    };

    /// <summary>"Fie", "Fie og Sofiepigen", "A, B og C".</summary>
    private static string JoinNames(IReadOnlyList<string> names) =>
        names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + " og " + names[^1];

    private static List<string> SplitAliases(string? aliases) =>
        (aliases ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    private static string GenderLabel(string gender) => Genders.FirstOrDefault(x => x.Value == gender).Label ?? "Ikke angivet";

    private static List<SelectListItem> GenderList(string? selected) =>
        Genders.Select(x => new SelectListItem(x.Label, x.Value, x.Value == selected)).ToList();

    private static List<SelectListItem> RelationList(string? selected) =>
        RelationTypes.Select(x => new SelectListItem(x.Label, x.Value, x.Value == selected)).ToList();
}
