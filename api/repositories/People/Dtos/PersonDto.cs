using api.Data.Models;

namespace api.Repositories.People.Dtos;

/// <summary>En person i personregistret.</summary>
public class PersonDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Kaldenavnene, i den rækkefølge de blev skrevet.</summary>
    public List<string> Aliases { get; set; } = [];

    public PersonGender Gender { get; set; }
    public DateOnly? BirthDate { get; set; }
    public bool IsSelf { get; set; }

    /// <summary>Antal oplysninger om personen (ikke de tekniske noter).</summary>
    public int FactCount { get; set; }

    /// <summary>Antal tekniske noter, assistenten har om personen (step 78).</summary>
    public int TechnicalNoteCount { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
