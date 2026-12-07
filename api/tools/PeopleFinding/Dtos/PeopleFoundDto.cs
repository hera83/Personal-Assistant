namespace api.Tools.PeopleFinding.Dtos;

/// <summary>Resultatet af Find person (step 75): personerne og en besked til modellen.</summary>
public class PeopleFoundDto
{
    public List<PersonFoundItemDto> People { get; set; } = [];
    public string Message { get; set; } = string.Empty;
}
