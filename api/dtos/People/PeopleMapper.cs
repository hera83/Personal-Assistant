using api.Data.Models;
using api.Managers.People.Dtos;
using api.Repositories.People.Dtos;

namespace api.Dtos.People;

public static class PeopleMapper
{
    public static GetAllPeopleResponseDto ToGetAllPeopleResponseDto(this PeopleOverviewDto overview) => new()
    {
        LearningAndMemory = overview.LearningAndMemory,
        People = overview.People.Select(x => Fill(x.Person, x.Age, x.RelationToSelf, new PersonListItemDto())).ToList()
    };

    public static T Fill<T>(this PersonDetailsDto details, T target) where T : PersonDetailsItemDto
    {
        Fill(details.Person, details.Age, details.RelationToSelf, target);
        target.LearningAndMemory = details.LearningAndMemory;
        target.Facts = details.Facts.Select(x => x.Fill(new PersonFactItemDto())).ToList();
        target.TechnicalNotes = details.TechnicalNotes.Select(x => x.Fill(new PersonFactItemDto())).ToList();
        target.Relations = details.Relations.Select(x => x.Fill(new PersonRelationItemDto())).ToList();
        return target;
    }

    public static T Fill<T>(this PersonFactDto fact, T target) where T : PersonFactItemDto
    {
        target.Id = fact.Id;
        target.Text = fact.Text;
        target.Source = fact.Source.ToString();
        target.Kind = fact.Kind.ToString();
        target.CreatedAt = fact.CreatedAt;
        target.UpdatedAt = fact.UpdatedAt;
        return target;
    }

    public static T Fill<T>(this PersonRelationViewDto relation, T target) where T : PersonRelationItemDto
    {
        target.Id = relation.Id;
        target.OtherPersonId = relation.OtherPersonId;
        target.OtherPersonName = relation.OtherPersonName;
        target.Type = relation.Type.ToString();
        target.Label = relation.Label;
        target.Word = relation.Word;
        target.Sentence = relation.Sentence;
        return target;
    }

    public static CreatePersonDto ToCreatePersonDto(this CreatePeopleRequestDto request) => new()
    {
        Person = new SavePersonDto
        {
            Name = request.Name,
            Aliases = request.Aliases,
            Gender = Enum.Parse<PersonGender>(request.Gender),
            BirthDate = request.BirthDate,
            IsSelf = request.IsSelf
        },
        Facts = request.Facts,
        FactSource = PersonFactSource.User,
        RelationToSelf = request.RelationToSelf is null ? null : Enum.Parse<PersonRelationType>(request.RelationToSelf),
        RelationToSelfLabel = request.RelationToSelfLabel
    };

    public static SavePersonDto ToSavePersonDto(this UpdatePeopleRequestDto request) => new()
    {
        Name = request.Name,
        Aliases = request.Aliases,
        Gender = Enum.Parse<PersonGender>(request.Gender),
        BirthDate = request.BirthDate,
        IsSelf = request.IsSelf
    };

    public static PersonRelationType ToPersonRelationType(this AddRelationPeopleRequestDto request) => Enum.Parse<PersonRelationType>(request.Type);

    public static PersonFactKind ToPersonFactKind(this AddFactPeopleRequestDto request) => Enum.Parse<PersonFactKind>(request.Kind);

    public static DeleteAllPeopleResponseDto ToDeleteAllPeopleResponseDto(int deleted) => new() { Deleted = deleted };

    private static T Fill<T>(PersonDto person, int? age, string? relationToSelf, T target) where T : PersonListItemDto
    {
        target.Id = person.Id;
        target.Name = person.Name;
        target.Aliases = person.Aliases;
        target.Gender = person.Gender.ToString();
        target.BirthDate = person.BirthDate;
        target.Age = age;
        target.IsSelf = person.IsSelf;
        target.RelationToSelf = relationToSelf;
        target.FactCount = person.FactCount;
        target.TechnicalNoteCount = person.TechnicalNoteCount;
        target.CreatedAt = person.CreatedAt;
        target.UpdatedAt = person.UpdatedAt;
        return target;
    }
}
