namespace web.Services.AssistantApi.Dtos.People;

/// <summary>En relation set fra personen: hvad den anden person er for personen.</summary>
public class PersonRelationDto
{
    public Guid Id { get; set; }
    public Guid OtherPersonId { get; set; }
    public string OtherPersonName { get; set; } = string.Empty;

    /// <summary>Spouse, Partner, Child, Parent, Sibling, Grandchild, Grandparent, Friend, Colleague eller Other (PersonRelationTypes).</summary>
    public string Type { get; set; } = string.Empty;

    public string? Label { get; set; }

    /// <summary>Ordet for den anden person, fx "far". Tomt for Other set fra den anden side.</summary>
    public string Word { get; set; } = string.Empty;

    /// <summary>Sætningen, fx "Jonas er Sofies far".</summary>
    public string Sentence { get; set; } = string.Empty;
}
