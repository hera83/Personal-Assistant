using api.Data.Models;

namespace api.Repositories.People.Dtos;

/// <summary>En ny relation: "PersonId er Type for RelatedPersonId".</summary>
public class CreatePersonRelationDto
{
    public Guid PersonId { get; set; }
    public Guid RelatedPersonId { get; set; }
    public PersonRelationType Type { get; set; }
    public string? Label { get; set; }
}
