using System.Linq.Expressions;
using api.Data.Models;
using api.Extensions;
using api.Repositories.People.Dtos;

namespace api.Repositories.People.Mappers;

public static class PersonMapper
{
    /// <summary>Kaldenavnene gemmes adskilt af komma og mellemrum.</summary>
    public const string AliasSeparator = ", ";

    /// <summary>Uden antallet af oplysninger, som repositoriet tæller for sig (en underforespørgsel i projektionen kan EF ikke oversætte her).</summary>
    public static readonly Expression<Func<Person, PersonDto>> ToDtoExpression = x => new PersonDto
    {
        Id = x.Id,
        Name = x.Name,
        Aliases = SplitAliases(x.Aliases),
        Gender = x.Gender,
        BirthDate = x.BirthDate,
        IsSelf = x.IsSelf,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<Person, PersonDto> CompiledToDto = ToDtoExpression.Compile();

    public static PersonDto ToDto(this Person entity) => CompiledToDto(entity);

    public static readonly Expression<Func<PersonFact, PersonFactDto>> ToFactDtoExpression = x => new PersonFactDto
    {
        Id = x.Id,
        PersonId = x.PersonId,
        Text = x.Text,
        Source = x.Source,
        Kind = x.Kind,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<PersonFact, PersonFactDto> CompiledToFactDto = ToFactDtoExpression.Compile();

    public static PersonFactDto ToDto(this PersonFact entity) => CompiledToFactDto(entity);

    public static readonly Expression<Func<PersonRelation, PersonRelationDto>> ToRelationDtoExpression = x => new PersonRelationDto
    {
        Id = x.Id,
        PersonId = x.PersonId,
        RelatedPersonId = x.RelatedPersonId,
        Type = x.Type,
        Label = x.Label,
        CreatedAt = x.CreatedAt
    };

    private static readonly Func<PersonRelation, PersonRelationDto> CompiledToRelationDto = ToRelationDtoExpression.Compile();

    public static PersonRelationDto ToDto(this PersonRelation entity) => CompiledToRelationDto(entity);

    public static Person ToEntity(this SavePersonDto dto, Guid userId)
    {
        var entity = new Person { UserId = userId };
        dto.ApplyTo(entity);
        return entity;
    }

    public static void ApplyTo(this SavePersonDto dto, Person entity)
    {
        entity.Name = dto.Name;
        entity.Aliases = JoinAliases(dto.Aliases);
        entity.Gender = dto.Gender;
        entity.BirthDate = dto.BirthDate;
        entity.IsSelf = dto.IsSelf;
    }

    public static PersonRelation ToEntity(this CreatePersonRelationDto dto, Guid userId) => new()
    {
        UserId = userId,
        PersonId = dto.PersonId,
        RelatedPersonId = dto.RelatedPersonId,
        Type = dto.Type,
        Label = dto.Type == PersonRelationType.Other ? dto.Label : null
    };

    /// <summary>Teksten, en oplysnings embedding beregnes ud fra (step 76): kun oplysningen, afkortet til maxChars.</summary>
    public static string EmbeddingText(string text, int maxChars) => text.Truncate(maxChars);

    public static string JoinAliases(IEnumerable<string> aliases) => string.Join(AliasSeparator, aliases);

    public static List<string> SplitAliases(string aliases) =>
        aliases.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
}
