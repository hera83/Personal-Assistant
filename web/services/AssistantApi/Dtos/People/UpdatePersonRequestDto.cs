namespace web.Services.AssistantApi.Dtos.People;

/// <summary>People/Update: navn, kaldenavne, køn, fødselsdato og Det er mig.</summary>
public class UpdatePersonRequestDto
{
    public string Name { get; set; } = string.Empty;
    public List<string> Aliases { get; set; } = [];
    public string Gender { get; set; } = PersonGenders.Unknown;
    public DateOnly? BirthDate { get; set; }
    public bool IsSelf { get; set; }
}
