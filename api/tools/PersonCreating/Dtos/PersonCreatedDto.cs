namespace api.Tools.PersonCreating.Dtos;

/// <summary>Resultatet af Opret person (step 75).</summary>
public class PersonCreatedDto
{
    /// <summary>Personregistrets eget id.</summary>
    public Guid PersonId { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Hvad personen er for brugeren, fx "din nabo", eller null.</summary>
    public string? Relation { get; set; }

    public int? Age { get; set; }
    public int FactCount { get; set; }
    public string Message { get; set; } = string.Empty;
}
