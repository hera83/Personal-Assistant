namespace api.Dtos.People;

/// <summary>Én person med oplysningerne og relationerne.</summary>
public class PersonDetailsItemDto : PersonListItemDto
{
    /// <summary>Er Læring og hukommelse slået til? Ellers bruger assistenten ikke personregistret.</summary>
    public bool LearningAndMemory { get; set; }

    /// <summary>Oplysningerne, ældste først.</summary>
    public List<PersonFactItemDto> Facts { get; set; } = [];

    public List<PersonRelationItemDto> Relations { get; set; } = [];
}
