using api.Data.Models;

namespace api.Repositories.People.Dtos;

/// <summary>En relation, som den er gemt: "PersonId er Type for RelatedPersonId".</summary>
public class PersonRelationDto
{
    public Guid Id { get; set; }
    public Guid PersonId { get; set; }
    public Guid RelatedPersonId { get; set; }
    public PersonRelationType Type { get; set; }
    public string? Label { get; set; }
    public DateTime CreatedAt { get; set; }
}
