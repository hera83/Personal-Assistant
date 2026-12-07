namespace api.Repositories.People.Dtos;

public class AddPersonRelationResultDto
{
    public AddPersonRelationOutcome Outcome { get; set; }

    /// <summary>Relationen, når Outcome er Success.</summary>
    public PersonRelationDto? Relation { get; set; }
}
