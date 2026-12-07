namespace web.ViewModels.People;

/// <summary>En relation på personens side som en sætning, fx "Sofie er Jonas' datter".</summary>
public class PersonRelationViewModel
{
    public Guid Id { get; set; }
    public Guid OtherPersonId { get; set; }
    public string OtherPersonName { get; set; } = string.Empty;
    public string Sentence { get; set; } = string.Empty;

    /// <summary>Begynder sætningen med den anden persons navn? Så bliver navnet et link til personen.</summary>
    public bool StartsWithOtherPerson => OtherPersonName.Length > 0 && Sentence.StartsWith(OtherPersonName, StringComparison.Ordinal);

    /// <summary>Resten af sætningen efter navnet, fx " er Sofies far".</summary>
    public string SentenceAfterName => StartsWithOtherPerson ? Sentence[OtherPersonName.Length..] : Sentence;
}
