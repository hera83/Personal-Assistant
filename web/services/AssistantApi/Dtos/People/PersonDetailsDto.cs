namespace web.Services.AssistantApi.Dtos.People;

/// <summary>Én person med oplysningerne, de tekniske noter (step 78) og relationerne set fra personen (People/GetById, Create og Update).</summary>
public class PersonDetailsDto : PersonListItemDto
{
    public bool LearningAndMemory { get; set; }
    public List<PersonFactDto> Facts { get; set; } = [];

    /// <summary>Assistentens tekniske noter om personen (step 78), fx et id i en MCP-server. Ikke med i Facts.</summary>
    public List<PersonFactDto> TechnicalNotes { get; set; } = [];
    public List<PersonRelationDto> Relations { get; set; } = [];
}
