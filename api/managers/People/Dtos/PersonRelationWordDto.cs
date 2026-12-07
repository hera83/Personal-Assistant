using api.Data.Models;

namespace api.Managers.People.Dtos;

/// <summary>Et relationsord som "datter", "min kone" eller "familien" (PersonRelationWords, step 75).</summary>
public class PersonRelationWordDto
{
    /// <summary>Det, personen er for brugeren. Den første type, brugeren har personer med, bruges, fx kone: ægtefælle, ellers kæreste.</summary>
    public List<PersonRelationType> Types { get; set; } = [];

    /// <summary>Kønnet, ordet siger ("datter" er Female). Unknown siger intet om kønnet.</summary>
    public PersonGender Gender { get; set; }

    /// <summary>Alle typerne på én gang ("familien": ægtefælle, kæreste, børn, forældre og søskende).</summary>
    public bool AllTypes { get; set; }

    /// <summary>Ordet betyder brugerens egne uden min, mit, mine eller vores foran ("børnene", "ungerne", "familien").</summary>
    public bool WithoutPossessive { get; set; }
}
