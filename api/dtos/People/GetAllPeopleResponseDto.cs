namespace api.Dtos.People;

public class GetAllPeopleResponseDto
{
    /// <summary>Er Læring og hukommelse slået til? Ellers bruger assistenten ikke personregistret.</summary>
    public bool LearningAndMemory { get; set; }

    /// <summary>Alle personer, brugeren selv først og så efter navn.</summary>
    public List<PersonListItemDto> People { get; set; } = [];
}
