namespace api.Data.Models;

/// <summary>
/// En person i brugerens personregister (step 73): brugeren selv (IsSelf), familien, venner og kolleger. Oplysningerne står i PersonFacts og
/// relationerne i PersonRelations, og begge slettes med personen. Bruger-ejet.
/// </summary>
public class Person : EntityBase
{
    public Guid UserId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Kaldenavne adskilt af komma, fx "Fie, Sofiepigen". Tom, når personen ikke har nogen.</summary>
    public string Aliases { get; set; } = string.Empty;

    public PersonGender Gender { get; set; } = PersonGender.Unknown;

    /// <summary>Fødselsdatoen. Alderen regnes ud fra den i dansk tid.</summary>
    public DateOnly? BirthDate { get; set; }

    /// <summary>Det er brugeren selv. Højst én person pr. bruger.</summary>
    public bool IsSelf { get; set; }
}
