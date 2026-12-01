namespace api.Managers.Projects.Dtos;

/// <summary>De forventede udfald for projekter (step 18). Controlleren oversætter dem til 404, 400 og 409.</summary>
public enum ProjectOutcome
{
    Success,
    NotFound,

    /// <summary>Ugyldige felter. Fejlen står i Error og feltet i Field.</summary>
    Invalid,

    /// <summary>Navnet bruges af et andet projekt eller af en anden mappe under Projekter.</summary>
    NameTaken
}
