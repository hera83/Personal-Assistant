namespace api.Managers.People.Dtos;

/// <summary>Personregistret til listen.</summary>
public class PeopleOverviewDto
{
    /// <summary>Læring og hukommelse er slået til. Ellers bruger assistenten ikke registret.</summary>
    public bool LearningAndMemory { get; set; }

    public List<PersonSummaryDto> People { get; set; } = [];
}
