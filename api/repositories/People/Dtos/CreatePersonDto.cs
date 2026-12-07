using api.Data.Models;

namespace api.Repositories.People.Dtos;

/// <summary>En ny person med de første oplysninger og evt. relationen til brugeren selv. Gemmes i én gemning.</summary>
public class CreatePersonDto
{
    public SavePersonDto Person { get; set; } = new();

    public List<string> Facts { get; set; } = [];

    public PersonFactSource FactSource { get; set; } = PersonFactSource.User;

    /// <summary>Hvad personen er for brugeren selv (fx Child), eller null. Kræver, at brugeren har en person med IsSelf.</summary>
    public PersonRelationType? RelationToSelf { get; set; }

    /// <summary>Betegnelsen, når RelationToSelf er Other.</summary>
    public string? RelationToSelfLabel { get; set; }
}
