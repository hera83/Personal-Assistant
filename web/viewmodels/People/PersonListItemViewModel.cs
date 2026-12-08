namespace web.ViewModels.People;

/// <summary>En række i personregistret.</summary>
public class PersonListItemViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsSelf { get; set; }

    /// <summary>"Dig", "Din datter", "Dit barnebarn", eller null uden relation til brugeren.</summary>
    public string? RelationText { get; set; }

    /// <summary>Alder, antal oplysninger og antal tekniske noter, når der er nogen, fx "11 år · 2 oplysninger · 1 teknisk note".</summary>
    public string MetaText { get; set; } = string.Empty;

    /// <summary>"Kaldes også Fie", eller null.</summary>
    public string? AliasesText { get; set; }
}
