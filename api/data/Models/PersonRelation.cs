namespace api.Data.Models;

/// <summary>
/// En relation i personregistret (step 73): "PersonId er Type for RelatedPersonId", fx Molly er barn (datter) af Heine. Gemmes én gang pr. par og
/// læses begge veje. Slettes med begge personer.
/// </summary>
public class PersonRelation : EntityBase
{
    public Guid UserId { get; set; }

    public Guid PersonId { get; set; }

    public Guid RelatedPersonId { get; set; }

    public PersonRelationType Type { get; set; }

    /// <summary>Betegnelsen, når Type er Other, fx "nabo". Ellers null.</summary>
    public string? Label { get; set; }
}
