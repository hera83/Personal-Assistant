using api.Repositories.People.Dtos;

namespace api.Managers.People.Dtos;

/// <summary>En person, Find person fandt (step 75), med de oplysninger, der passer til søgningen, først.</summary>
public class PersonFoundDto
{
    public PersonDto Person { get; set; } = new();

    /// <summary>Alderen i dag i dansk tid, eller null uden fødselsdato.</summary>
    public int? Age { get; set; }

    /// <summary>Det, personen er for brugeren, fx "datter", eller null.</summary>
    public string? RelationToSelf { get; set; }

    /// <summary>Oplysningerne, de der passer til søgningen, først. Tom, når der søges efter alle.</summary>
    public List<string> Facts { get; set; } = [];

    /// <summary>Antal oplysninger om personen i alt.</summary>
    public int FactCount { get; set; }
}
