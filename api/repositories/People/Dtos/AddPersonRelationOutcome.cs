namespace api.Repositories.People.Dtos;

/// <summary>Udfaldet af at tilføje en relation.</summary>
public enum AddPersonRelationOutcome
{
    Success,

    /// <summary>En af personerne findes ikke hos brugeren.</summary>
    NotFound,

    /// <summary>De to personer har allerede en relation (i den ene eller den anden retning).</summary>
    Exists
}
