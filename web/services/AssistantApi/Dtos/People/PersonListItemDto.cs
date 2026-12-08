namespace web.Services.AssistantApi.Dtos.People;

/// <summary>En person i personregistret (api's People/GetAll).</summary>
public class PersonListItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<string> Aliases { get; set; } = [];

    /// <summary>Unknown, Female eller Male (PersonGenders).</summary>
    public string Gender { get; set; } = string.Empty;

    public DateOnly? BirthDate { get; set; }

    /// <summary>Alderen i hele år i dansk tid, eller null uden fødselsdato.</summary>
    public int? Age { get; set; }

    /// <summary>Det er mig: personen er brugeren selv.</summary>
    public bool IsSelf { get; set; }

    /// <summary>Hvad personen er for brugeren, fx "datter" eller "nabo", eller null uden relation til brugeren.</summary>
    public string? RelationToSelf { get; set; }

    /// <summary>Antal oplysninger uden de tekniske noter.</summary>
    public int FactCount { get; set; }

    /// <summary>Antal tekniske noter (step 78).</summary>
    public int TechnicalNoteCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
