using api.Repositories.People.Dtos;

namespace api.Managers.People.Dtos;

/// <summary>Én person med oplysningerne og relationerne set fra personen.</summary>
public class PersonDetailsDto
{
    public bool LearningAndMemory { get; set; }
    public PersonDto Person { get; set; } = new();
    public int? Age { get; set; }
    public string? RelationToSelf { get; set; }
    public List<PersonFactDto> Facts { get; set; } = [];
    public List<PersonRelationViewDto> Relations { get; set; } = [];
}
