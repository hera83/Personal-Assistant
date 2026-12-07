namespace api.Dtos.People;

/// <summary>En relation set fra personen: den anden person, og hvad den anden er for personen.</summary>
public class PersonRelationItemDto
{
    public Guid Id { get; set; }
    public Guid OtherPersonId { get; set; }
    public string OtherPersonName { get; set; } = string.Empty;

    /// <summary>Hvad den anden er for personen: Spouse, Partner, Child, Parent, Sibling, Grandchild, Grandparent, Friend, Colleague eller Other.</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>Betegnelsen for Other, fx "nabo".</summary>
    public string? Label { get; set; }

    /// <summary>Ordet efter den andens køn, fx "far". Tomt for Other set fra den anden side.</summary>
    public string Word { get; set; } = string.Empty;

    /// <summary>Relationen som en sætning, fx "Jonas er Sofies far".</summary>
    public string Sentence { get; set; } = string.Empty;
}
