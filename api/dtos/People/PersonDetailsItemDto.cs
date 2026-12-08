namespace api.Dtos.People;

/// <summary>Én person med oplysningerne, de tekniske noter og relationerne.</summary>
public class PersonDetailsItemDto : PersonListItemDto
{
    /// <summary>Er Læring og hukommelse slået til? Ellers bruger assistenten ikke personregistret.</summary>
    public bool LearningAndMemory { get; set; }

    /// <summary>Oplysningerne, ældste først.</summary>
    public List<PersonFactItemDto> Facts { get; set; } = [];

    /// <summary>
    /// Assistentens tekniske noter (step 78), ældste først: det, assistenten har skrevet til sin egen hjælp om personen, fx et id i en MCP-server, og
    /// hvilke funktioner der giver hvad. Assistenten skriver dem uden at spørge. De kan rettes og slettes som oplysningerne.
    /// </summary>
    public List<PersonFactItemDto> TechnicalNotes { get; set; } = [];

    public List<PersonRelationItemDto> Relations { get; set; } = [];
}
