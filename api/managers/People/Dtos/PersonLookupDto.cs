using api.Repositories.People.Dtos;

namespace api.Managers.People.Dtos;

/// <summary>Personen til et værktøj ud fra navnet, id'et eller "mig" (step 75), eller fejlen, modellen skal have.</summary>
public class PersonLookupDto
{
    public PersonDto? Person { get; set; }

    /// <summary>Det, modellen skrev, når personen er fundet ud fra et navn, der ligner, eller et relationsord ("min datter"). Null ved et præcist navn.</summary>
    public string? MatchedFrom { get; set; }

    /// <summary>Fejlen til modellen, når Person er null: hvorfor, og hvad den kan gøre.</summary>
    public string? Error { get; set; }
}
