namespace web.Services.AssistantApi.Dtos.People;

/// <summary>People/Create: en ny person med relationen til brugeren og de første oplysninger.</summary>
public class CreatePersonRequestDto
{
    public string Name { get; set; } = string.Empty;
    public List<string> Aliases { get; set; } = [];
    public string Gender { get; set; } = PersonGenders.Unknown;
    public DateOnly? BirthDate { get; set; }
    public bool IsSelf { get; set; }

    /// <summary>Hvad personen er for brugeren (PersonRelationTypes), eller null. Kræver, at brugeren findes i registret.</summary>
    public string? RelationToSelf { get; set; }

    /// <summary>Betegnelsen ved Other, fx "nabo".</summary>
    public string? RelationToSelfLabel { get; set; }

    public List<string> Facts { get; set; } = [];
}
