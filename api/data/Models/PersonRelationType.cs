namespace api.Data.Models;

/// <summary>
/// Hvad en person er for en anden i personregistret (step 73). Relationen gemmes én gang og læses begge veje (barn og forælder, barnebarn og
/// bedsteforælder, resten er ens begge veje). Alt andet (nabo, chef, tandlæge) er Other med en egen betegnelse.
/// </summary>
public enum PersonRelationType
{
    Spouse,
    Partner,
    Child,
    Parent,
    Sibling,
    Grandchild,
    Grandparent,
    Friend,
    Colleague,
    Other
}
