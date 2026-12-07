namespace web.Services.AssistantApi.Dtos.People;

/// <summary>Én person med oplysningerne og relationerne set fra personen (People/GetById, Create og Update).</summary>
public class PersonDetailsDto : PersonListItemDto
{
    public bool LearningAndMemory { get; set; }
    public List<PersonFactDto> Facts { get; set; } = [];
    public List<PersonRelationDto> Relations { get; set; } = [];
}
