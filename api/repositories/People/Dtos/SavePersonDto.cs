using api.Data.Models;

namespace api.Repositories.People.Dtos;

/// <summary>En ny eller rettet person. Felterne er renset af manageren.</summary>
public class SavePersonDto
{
    public string Name { get; set; } = string.Empty;
    public List<string> Aliases { get; set; } = [];
    public PersonGender Gender { get; set; }
    public DateOnly? BirthDate { get; set; }

    /// <summary>Det er brugeren selv. Fjernes fra den person, der var det før.</summary>
    public bool IsSelf { get; set; }
}
