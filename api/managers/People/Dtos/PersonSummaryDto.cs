using api.Repositories.People.Dtos;

namespace api.Managers.People.Dtos;

/// <summary>En person på listen med alderen og det, personen er for brugeren.</summary>
public class PersonSummaryDto
{
    public PersonDto Person { get; set; } = new();

    /// <summary>Alderen i dag i dansk tid, eller null uden fødselsdato.</summary>
    public int? Age { get; set; }

    /// <summary>Det, personen er for brugeren selv, fx "datter", eller null uden en relation til brugeren.</summary>
    public string? RelationToSelf { get; set; }
}
