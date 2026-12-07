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

    public int FactCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
