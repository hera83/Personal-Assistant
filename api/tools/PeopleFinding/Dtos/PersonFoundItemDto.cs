namespace api.Tools.PeopleFinding.Dtos;

/// <summary>En person, Find person fandt: id, navn, hvad personen er for brugeren, alder, kaldenavne og oplysningerne, der passer, først.</summary>
public class PersonFoundItemDto
{
    /// <summary>Personregistrets eget id (step 81: personId, så det ikke forveksles med et id i en anden funktion).</summary>
    public Guid PersonId { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Hvad personen er for brugeren, fx "din datter", "brugeren selv", eller null.</summary>
    public string? Relation { get; set; }

    public int? Age { get; set; }
    public List<string> Aliases { get; set; } = [];
    public List<string> Facts { get; set; } = [];

    /// <summary>Antal oplysninger i alt. Flere end Facts ses med get_person.</summary>
    public int FactCount { get; set; }
}
