namespace web.Services.AssistantApi.Dtos.People;

/// <summary>Svaret fra People/GetAll: personerne med brugeren selv først og så efter navn.</summary>
public class PeopleOverviewDto
{
    /// <summary>Indstillingen Læring og hukommelse. Er den slået fra, bruger assistenten ikke registret.</summary>
    public bool LearningAndMemory { get; set; }

    public List<PersonListItemDto> People { get; set; } = [];
}
