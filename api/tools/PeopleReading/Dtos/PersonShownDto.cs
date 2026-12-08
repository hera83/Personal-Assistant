namespace api.Tools.PeopleReading.Dtos;

/// <summary>Resultatet af Vis person (step 75): alt om personen og en besked til modellen.</summary>
public class PersonShownDto
{
    /// <summary>Personregistrets eget id (step 81: personId, så det ikke forveksles med et id i en anden funktion).</summary>
    public Guid PersonId { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<string> Aliases { get; set; } = [];

    /// <summary>"kvinde eller pige", "mand eller dreng" eller null, når det ikke er angivet.</summary>
    public string? Gender { get; set; }

    /// <summary>Fødselsdatoen som ÅÅÅÅ-MM-DD, eller null.</summary>
    public string? BirthDate { get; set; }

    public int? Age { get; set; }
    public bool IsUser { get; set; }

    /// <summary>Hvad personen er for brugeren, fx "din datter", eller null.</summary>
    public string? Relation { get; set; }

    public List<string> Facts { get; set; } = [];

    /// <summary>Dine egne tekniske noter om personen (step 78) med id'et, som save_technical_note (replaces) og delete_technical_note bruger.</summary>
    public List<TechnicalNoteItemDto> TechnicalNotes { get; set; } = [];

    /// <summary>Relationerne som sætninger, fx "Emma er Sofies veninde".</summary>
    public List<string> Relations { get; set; } = [];

    public string Message { get; set; } = string.Empty;
}
