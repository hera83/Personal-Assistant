namespace api.Repositories.People.Dtos;

/// <summary>Hele brugerens personregister: personerne, oplysningerne og relationerne. Registret er lille (højst 500 personer).</summary>
public class PersonRegisterDto
{
    public List<PersonDto> People { get; set; } = [];
    public List<PersonFactDto> Facts { get; set; } = [];
    public List<PersonRelationDto> Relations { get; set; } = [];
}
