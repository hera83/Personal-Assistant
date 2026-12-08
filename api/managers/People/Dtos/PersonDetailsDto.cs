using api.Repositories.People.Dtos;

namespace api.Managers.People.Dtos;

/// <summary>Én person med oplysningerne, de tekniske noter (step 78) og relationerne set fra personen.</summary>
public class PersonDetailsDto
{
    public bool LearningAndMemory { get; set; }
    public PersonDto Person { get; set; } = new();
    public int? Age { get; set; }
    public string? RelationToSelf { get; set; }
    /// <summary>Oplysningerne (Kind Fact), ældste først.</summary>
    public List<PersonFactDto> Facts { get; set; } = [];

    /// <summary>Assistentens tekniske noter (Kind Technical, step 78), ældste først.</summary>
    public List<PersonFactDto> TechnicalNotes { get; set; } = [];

    public List<PersonRelationViewDto> Relations { get; set; } = [];
}
