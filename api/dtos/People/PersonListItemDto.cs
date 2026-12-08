namespace api.Dtos.People;

/// <summary>En person på listen i personregistret.</summary>
public class PersonListItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Kaldenavnene.</summary>
    public List<string> Aliases { get; set; } = [];

    /// <summary>Female, Male eller Unknown.</summary>
    public string Gender { get; set; } = string.Empty;

    public DateOnly? BirthDate { get; set; }

    /// <summary>Alderen i dag i dansk tid, eller null uden fødselsdato.</summary>
    public int? Age { get; set; }

    /// <summary>Det er brugeren selv (Det er mig).</summary>
    public bool IsSelf { get; set; }

    /// <summary>Det, personen er for brugeren, fx "datter", eller null.</summary>
    public string? RelationToSelf { get; set; }

    /// <summary>Antal oplysninger (ikke de tekniske noter).</summary>
    public int FactCount { get; set; }

    /// <summary>Antal tekniske noter, assistenten har om personen (step 78).</summary>
    public int TechnicalNoteCount { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
